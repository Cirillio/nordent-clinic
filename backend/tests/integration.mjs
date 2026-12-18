// Runs catalog, schedule, exception, room transfer and slot checks against a disposable database on the Compose SQL Server.
import assert from 'node:assert/strict';
import { execFileSync, spawn } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../', import.meta.url));
const database = `NordentTest_${randomUUID().replaceAll('-', '')}`;
const dotnet = process.env.NORDENT_DOTNET || 'dotnet';
const project = 'backend/Nordent.Api';
const staffToken = randomUUID();
let server;
let created = false;

const SEED_HYGIENE = '11111111-1111-1111-1111-111111111106';
const SEED_DIAGNOSTICS = '11111111-1111-1111-1111-111111111101';
const SEED_DOCTOR_KOVALEV = '33333333-3333-3333-3333-333333333301';
const SEED_DOCTOR_LEBEDEVA = '33333333-3333-3333-3333-333333333305';
const SEED_ROOM_1 = '22222222-2222-2222-2222-222222222201';
const SEED_ROOM_2 = '22222222-2222-2222-2222-222222222202';
const SEED_ROOM_4 = '22222222-2222-2222-2222-222222222204';

// Keeps command output out of logs because Compose config contains credentials.
function run(program, args, options = {}) {
  return execFileSync(program, args, { cwd: root, encoding: 'utf8', stdio: ['pipe', 'pipe', 'pipe'], ...options });
}

// Uses the password inside the container and isolates each query to the test database.
function sql(query, target = database) {
  return run('docker', ['compose', 'exec', '-T', 'mssql', 'sh', '-c',
    'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; exec /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -d "$1"',
    'sh', target], { input: query });
}

// Selects a temporary port for the API process.
async function freePort() {
  const socket = createServer();
  await new Promise((resolve, reject) => socket.once('error', reject).listen(0, '127.0.0.1', resolve));
  const value = socket.address().port;
  await new Promise(resolve => socket.close(resolve));
  return value;
}

async function jsonRequest(url, options = {}) {
  const res = await fetch(url, {
    ...options,
    headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${staffToken}`, ...options.headers }
  });
  const text = await res.text();
  return { status: res.status, body: text ? JSON.parse(text) : null };
}

try {
  const config = JSON.parse(run('docker', ['compose', 'config', '--format', 'json']));
  const source = config.services.backend.environment.ConnectionStrings__DefaultConnection;
  const port = config.services.mssql.ports.find(item => item.target === 1433).published;
  const connection = source.replace(/Server=mssql,1433/i, `Server=127.0.0.1,${port}`)
    .replace(/Database=[^;]*/i, `Database=${database}`);
  if (!connection.includes(`Database=${database}`) || !connection.includes(`Server=127.0.0.1,${port}`)) {
    throw new Error('Cannot isolate the test database and SQL Server');
  }
  const env = { ...process.env, ConnectionStrings__DefaultConnection: connection, DOTNET_NOLOGO: '1', StaffAccess__DevelopmentToken: staffToken };
  sql(`CREATE DATABASE [${database}];`, 'master');
  created = true;
  const ef = ['tool', 'run', 'dotnet-ef', 'database', 'update', '--project', project, '--startup-project', project];
  run(dotnet, ef, { env });
  run(dotnet, ef, { env });

  // Custom catalog isolation checks
  const service = randomUUID(), active = randomUUID(), inactive = randomUUID();
  sql(`
INSERT INTO Services (Id, Name, Price, IsStartingPrice, DurationMinutes, IsActive) VALUES ('${service}', 'Integration service', 100, 0, 60, 1);
INSERT INTO Doctors (Id, FullName, Specialty, IsActive) VALUES ('${active}', 'Integration active', 'Dentist', 1), ('${inactive}', 'Integration inactive', 'Dentist', 0);
INSERT INTO DoctorServices (DoctorId, ServiceId, DurationMinutes) VALUES ('${active}', '${service}', 45), ('${inactive}', '${service}', 60);
`);
  sql(`
BEGIN TRY
  INSERT INTO DoctorServices (DoctorId, ServiceId, DurationMinutes) VALUES ('${active}', '${service}', 45);
  THROW 51000, 'Duplicate link accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorServices (DoctorId, ServiceId, DurationMinutes) VALUES ('${randomUUID()}', '${service}', 45);
  THROW 51000, 'Missing doctor accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
`);

  const apiPort = await freePort();
  const base = `http://127.0.0.1:${apiPort}`;
  server = spawn(dotnet, ['run', '--project', project, '--no-build', '--no-launch-profile'], {
    cwd: root, env: { ...env, ASPNETCORE_URLS: base, ASPNETCORE_ENVIRONMENT: 'Development' }, stdio: 'ignore'
  });

  let ready = false;
  for (let i = 0; i < 80; i++) {
    if (server.exitCode !== null) throw new Error(`API exited with ${server.exitCode}`);
    try {
      const ping = await fetch(`${base}/api/ping`);
      if (ping.ok) { ready = true; break; }
    } catch { await delay(250); }
  }
  if (!ready) throw new Error('API did not become ready');

  // 1. Doctors & Rooms catalog checks
  const doctorsRes = await jsonRequest(`${base}/api/doctors?serviceId=${service}`);
  assert.equal(doctorsRes.status, 200);
  assert.deepEqual(doctorsRes.body.map(d => [d.id, d.durationMinutes]), [[active, 45]]);
  assert.equal((await fetch(`${base}/api/doctors?serviceId=${randomUUID()}`)).status, 404);
  assert.equal((await fetch(`${base}/api/doctors?serviceId=invalid`)).status, 400);

  const roomsRes = await jsonRequest(`${base}/api/rooms`);
  assert.equal(roomsRes.status, 200);
  assert.equal(roomsRes.body.length, 4);

  // 2. Slots on regular weekday (2026-12-21 is Monday): Lebedeva has 09:00-13:00 & 14:00-18:00, 45 min hygiene
  const mondaySlots = await jsonRequest(`${base}/api/slots?serviceId=${SEED_HYGIENE}&date=2026-12-21&doctorId=${SEED_DOCTOR_LEBEDEVA}`);
  assert.equal(mondaySlots.status, 200);
  assert.equal(mondaySlots.body.timeZone, 'Asia/Novosibirsk');
  const starts = mondaySlots.body.slots.map(s => s.startLocalTime);
  assert.ok(starts.includes('09:00:00'));
  assert.ok(starts.includes('12:15:00'));
  assert.ok(!starts.includes('12:30:00'), '12:30 + 45m must not cross 13:00 break');
  assert.ok(starts.includes('14:00:00'));
  assert.ok(starts.includes('17:15:00'));

  // 3. Day-off exception closes the day completely
  const dayOff = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_LEBEDEVA}/schedules/exceptions`, {
    method: 'PUT',
    body: JSON.stringify({ localDate: '2026-12-21', reason: 'Отпуск', intervals: [] })
  });
  assert.equal(dayOff.status, 200);
  const closedSlots = await jsonRequest(`${base}/api/slots?serviceId=${SEED_HYGIENE}&date=2026-12-21&doctorId=${SEED_DOCTOR_LEBEDEVA}`);
  assert.equal(closedSlots.status, 200);
  assert.equal(closedSlots.body.slots.length, 0);

  // 4. Extra shift via exception for a doctor without any weekly version (active) on Sunday 2026-12-27
  const extraShift = await jsonRequest(`${base}/api/doctors/${active}/schedules/exceptions`, {
    method: 'PUT',
    body: JSON.stringify({
      localDate: '2026-12-27',
      reason: 'Разовая смена',
      intervals: [{ startLocalTime: '10:00:00', endLocalTime: '11:30:00', roomId: SEED_ROOM_4 }]
    })
  });
  assert.equal(extraShift.status, 200);
  const extraSlots = await jsonRequest(`${base}/api/slots?serviceId=${service}&date=2026-12-27&doctorId=${active}`);
  assert.equal(extraSlots.status, 200);
  assert.deepEqual(extraSlots.body.slots.map(s => s.startLocalTime), ['10:00:00', '10:15:00', '10:30:00', '10:45:00']);

  const scheduleUrl = `${base}/api/doctors/${active}/schedules/exceptions`;
  assert.equal((await fetch(scheduleUrl)).status, 401);
  const anonymousWrite = await fetch(scheduleUrl, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ localDate: '2026-12-27', intervals: [] })
  });
  assert.equal(anonymousWrite.status, 401);

  const otherDoctor = randomUUID();
  sql(`INSERT INTO Doctors (Id, FullName, Specialty, IsActive)
    VALUES ('${otherDoctor}', 'Integration room conflict', 'Dentist', 1);`);
  const exceptionVersionClash = await jsonRequest(`${base}/api/doctors/${otherDoctor}/schedules/versions`, {
    method: 'POST',
    body: JSON.stringify({
      validFrom: '2026-12-27',
      validTo: '2026-12-28',
      intervals: [{ dayOfWeek: 7, startLocalTime: '10:30:00', endLocalTime: '12:00:00', roomId: SEED_ROOM_4 }]
    })
  });
  assert.equal(exceptionVersionClash.status, 409);
  const ownDayOff = await jsonRequest(`${base}/api/doctors/${otherDoctor}/schedules/exceptions`, {
    method: 'PUT',
    body: JSON.stringify({ localDate: '2026-12-27', intervals: [] })
  });
  assert.equal(ownDayOff.status, 200);
  const maskedConflict = await jsonRequest(`${base}/api/doctors/${otherDoctor}/schedules/versions`, {
    method: 'POST',
    body: JSON.stringify({
      validFrom: '2026-12-27',
      validTo: '2026-12-28',
      intervals: [{ dayOfWeek: 7, startLocalTime: '10:30:00', endLocalTime: '12:00:00', roomId: SEED_ROOM_4 }]
    })
  });
  assert.equal(maskedConflict.status, 201);


  // 5. Room conflict on same date (409)
  const roomClash = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/exceptions`, {
    method: 'PUT',
    body: JSON.stringify({
      localDate: '2026-12-27',
      reason: 'Конфликт кабинета',
      intervals: [{ startLocalTime: '10:30:00', endLocalTime: '12:00:00', roomId: SEED_ROOM_4 }]
    })
  });
  assert.equal(roomClash.status, 409);

  // 6. Overlapping weekly version period for same doctor (409)
  const versionClash = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/versions`, {
    method: 'POST',
    body: JSON.stringify({
      validFrom: '2027-01-01',
      validTo: null,
      intervals: [{ dayOfWeek: 1, startLocalTime: '09:00:00', endLocalTime: '12:00:00', roomId: SEED_ROOM_1 }]
    })
  });
  assert.equal(versionClash.status, 409);

  // 7. Room transfer for a single date (2026-12-21 Monday: Kovalev 09:00-13:00 Room1 -> Room4, freed by Lebedeva's day-off)
  const preview = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/room-transfer`, {
    method: 'POST',
    body: JSON.stringify({
      localDate: '2026-12-21',
      startLocalTime: '09:00:00',
      endLocalTime: '13:00:00',
      targetRoomId: SEED_ROOM_4,
      reason: '',
      confirm: false
    })
  });
  assert.equal(preview.status, 200);
  assert.equal(preview.body.applied, false);
  assert.equal(preview.body.resultingDayIntervals.length, 2);

  const applied = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/room-transfer`, {
    method: 'POST',
    body: JSON.stringify({
      localDate: '2026-12-21',
      startLocalTime: '09:00:00',
      endLocalTime: '13:00:00',
      targetRoomId: SEED_ROOM_4,
      reason: '  ',
      confirm: true,
      previewToken: preview.body.previewToken
    })
  });
  assert.equal(applied.status, 200);
  assert.equal(applied.body.applied, true);
  assert.deepEqual(
    applied.body.resultingDayIntervals.map(i => [i.startLocalTime, i.roomId]),
    [['09:00:00', SEED_ROOM_4], ['14:00:00', SEED_ROOM_1]]
  );

  const staleConfirmation = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/room-transfer`, {
    method: 'POST',
    body: JSON.stringify({
      localDate: '2026-12-21', startLocalTime: '09:00:00', endLocalTime: '13:00:00',
      targetRoomId: SEED_ROOM_4, reason: null, confirm: true,
      previewToken: preview.body.previewToken
    })
  });
  assert.equal(staleConfirmation.status, 409);

  // Verify room transfer conflict against occupied Room2 on Monday 2026-12-21 (Morozov works in Room2 on Mon)
  const transferConflict = await jsonRequest(`${base}/api/doctors/${SEED_DOCTOR_KOVALEV}/schedules/room-transfer`, {
    method: 'POST',
    body: JSON.stringify({
      localDate: '2026-12-21',
      startLocalTime: '14:00:00',
      endLocalTime: '18:00:00',
      targetRoomId: SEED_ROOM_2,
      confirm: false
    })
  });
  assert.equal(transferConflict.status, 409);

  // Verify Kovalev slots on 2026-12-21 reflect Room4 in morning and Room1 in afternoon
  const kovalevSlots = await jsonRequest(`${base}/api/slots?serviceId=${SEED_DIAGNOSTICS}&date=2026-12-21&doctorId=${SEED_DOCTOR_KOVALEV}`);
  assert.equal(kovalevSlots.status, 200);
  assert.equal(kovalevSlots.body.slots.find(s => s.startLocalTime === '09:00:00')?.roomId, SEED_ROOM_4);
  assert.equal(kovalevSlots.body.slots.find(s => s.startLocalTime === '14:00:00')?.roomId, SEED_ROOM_1);

  // Add isolated fixtures after the seed counts and room conflicts have been checked.
  const exceptionDoctor = randomUUID();
  const exceptionRoom = randomUUID();
  const exceptionId = randomUUID();
  sql(`
INSERT INTO Doctors (Id, FullName, Specialty, IsActive) VALUES ('${exceptionDoctor}', 'Exception doctor', 'Dentist', 1);
INSERT INTO Rooms (Id, Name, IsActive) VALUES ('${exceptionRoom}', 'Exception room', 1);
INSERT INTO DoctorScheduleExceptions (Id, DoctorId, LocalDate, Reason) VALUES ('${exceptionId}', '${exceptionDoctor}', '2026-02-01', NULL);
BEGIN TRY
  INSERT INTO DoctorScheduleExceptions (Id, DoctorId, LocalDate, Reason) VALUES ('${randomUUID()}', '${exceptionDoctor}', '2026-02-01', NULL);
  THROW 51000, 'Duplicate exception accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorScheduleExceptions (Id, DoctorId, LocalDate, Reason) VALUES ('${randomUUID()}', '${randomUUID()}', '2026-02-02', NULL);
  THROW 51000, 'Missing exception doctor accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorScheduleExceptionIntervals (Id, ExceptionId, RoomId, StartLocalTime, EndLocalTime) VALUES ('${randomUUID()}', '${randomUUID()}', '${exceptionRoom}', '09:00', '10:00');
  THROW 51000, 'Missing exception parent accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorScheduleExceptionIntervals (Id, ExceptionId, RoomId, StartLocalTime, EndLocalTime) VALUES ('${randomUUID()}', '${exceptionId}', '${randomUUID()}', '09:00', '10:00');
  THROW 51000, 'Missing exception room accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorScheduleExceptionIntervals (Id, ExceptionId, RoomId, StartLocalTime, EndLocalTime) VALUES ('${randomUUID()}', '${exceptionId}', '${exceptionRoom}', '10:00', '10:00');
  THROW 51000, 'Empty exception interval accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
INSERT INTO DoctorScheduleExceptionIntervals (Id, ExceptionId, RoomId, StartLocalTime, EndLocalTime) VALUES ('${randomUUID()}', '${exceptionId}', '${exceptionRoom}', '09:00', '10:00');
`);

  const version = randomUUID();
  const closedRoom = randomUUID();
  sql(`
INSERT INTO Rooms (Id, Name, IsActive) VALUES ('${closedRoom}', 'Closed room', 0);
INSERT INTO DoctorServices (DoctorId, ServiceId, DurationMinutes) VALUES ('${exceptionDoctor}', '${service}', 45);
INSERT INTO DoctorScheduleVersions (Id, DoctorId, ValidFrom, ValidTo)
VALUES ('${version}', '${exceptionDoctor}', '20260105', '20260202');
INSERT INTO DoctorWeeklySchedules (Id, ScheduleVersionId, DayOfWeek, StartLocalTime, EndLocalTime, RoomId)
VALUES (NEWID(), '${version}', 1, '09:00', '09:45', '${exceptionRoom}'),
       (NEWID(), '${version}', 1, '10:00', '10:45', '${closedRoom}');
INSERT INTO DoctorScheduleExceptionIntervals (Id, ExceptionId, RoomId, StartLocalTime, EndLocalTime)
VALUES (NEWID(), '${exceptionId}', '${closedRoom}', '11:00', '12:00');
`);

  // Both version boundaries fall on Mondays, so weekday filtering cannot mask a date bug.
  const slotUrl = `${base}/api/slots?serviceId=${service}&doctorId=${exceptionDoctor}`;
  const firstDay = await jsonRequest(`${slotUrl}&date=2026-01-05`);
  assert.equal(firstDay.status, 200);
  assert.equal(firstDay.body.slots.length, 1);
  const [firstSlot] = firstDay.body.slots;
  assert.equal(firstSlot.roomId, exceptionRoom);
  assert.equal(firstSlot.durationMinutes, 45);
  assert.equal(firstSlot.startAtUtc, '2026-01-05T02:00:00+00:00');
  assert.equal(firstSlot.endAtUtc, '2026-01-05T02:45:00+00:00');
  const lastDay = await jsonRequest(`${slotUrl}&date=2026-02-02`);
  assert.equal(lastDay.status, 200);
  assert.deepEqual(lastDay.body.slots, []);
  const sunday = await jsonRequest(`${slotUrl}&date=2026-02-01`);
  assert.equal(sunday.status, 200);
  assert.deepEqual(sunday.body.slots.map(slot => slot.roomId), [exceptionRoom, exceptionRoom]);

  const byDoctor = `${base}/api/slots?serviceId=${service}&date=2026-01-05&doctorId=`;
  assert.equal((await jsonRequest(byDoctor + inactive)).status, 404);
  assert.equal((await jsonRequest(byDoctor + otherDoctor)).status, 404);
  sql(`UPDATE Services SET IsActive = 0 WHERE Id = '${service}'`);
  assert.equal((await jsonRequest(byDoctor + exceptionDoctor)).status, 404);

  console.log('Catalog, schedule, exception, room transfer and slot integration checks passed.');
} catch (error) {
  console.error(`Integration checks failed: ${error.message.split('\n')[0]}`);
  process.exitCode = 1;
} finally {
  if (server) {
    const stopped = new Promise(resolve => server.once('exit', resolve));
    if (server.exitCode === null) { server.kill(); await stopped; }
  }
  if (created) {
    try {
      sql(`ALTER DATABASE [${database}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${database}];`, 'master');
    } catch {
      console.error(`Could not drop disposable database ${database}; remove it manually.`);
      process.exitCode = 1;
    }
  }
}
