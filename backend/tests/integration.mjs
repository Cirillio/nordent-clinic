// Integration checks use a disposable database on the Compose SQL Server.
// Run from the repository root: node backend/tests/integration.mjs
import { execFileSync, spawn } from 'node:child_process';
import { randomUUID } from 'node:crypto';
import { createServer } from 'node:net';
import { setTimeout as delay } from 'node:timers/promises';
import assert from 'node:assert/strict';

const root = new URL('../../', import.meta.url).pathname;
const db = `NordentTest_${randomUUID().replaceAll('-', '')}`;
const dotnet = process.env.NORDENT_DOTNET || 'dotnet';
const project = 'backend/Nordent.Api';
const id = () => randomUUID();
const [active, hidden, unlinked, service, hiddenService, interval] = Array.from({ length: 6 }, id);
let server;
let failed = false;
let created = false;

function run(program, args, options = {}) {
  return execFileSync(program, args, { cwd: root, encoding: 'utf8', stdio: ['pipe', 'pipe', 'pipe'], ...options });
}
function sql(query, database = db) {
  // The password is expanded inside the container and never placed in command arguments on the host.
  return run('docker', ['compose', 'exec', '-T', 'mssql', 'sh', '-c',
    '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d "$1"', 'sh', database], { input: query });
}
function sqlAsync(query) {
  return new Promise((resolve, reject) => {
    const child = spawn('docker', ['compose', 'exec', '-T', 'mssql', 'sh', '-c',
      '/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "$MSSQL_SA_PASSWORD" -C -b -d "$1"', 'sh', db],
      { cwd: root, stdio: ['pipe', 'ignore', 'ignore'] });
    child.once('error', reject);
    child.once('exit', code => code === 0 ? resolve() : reject(new Error(`sqlcmd exited ${code}`)));
    child.stdin.end(query);
  });
}
async function port() {
  const socket = createServer();
  await new Promise((resolve, reject) => socket.once('error', reject).listen(0, '127.0.0.1', resolve));
  const value = socket.address().port;
  await new Promise(resolve => socket.close(resolve));
  return value;
}
async function request(path, expected = 200) {
  const response = await fetch(`http://127.0.0.1:${apiPort}${path}`);
  assert.equal(response.status, expected, `${path}: HTTP status`);
  return response.json();
}
let apiPort;
try {
  const config = JSON.parse(run('docker', ['compose', 'config', '--format', 'json']));
  const source = config.services.backend.environment.ConnectionStrings__DefaultConnection;
  const sqlPort = config.services.mssql.ports.find(p => p.target === 1433).published;
  const connection = source.replace(/Server=mssql,1433/i, `Server=127.0.0.1,${sqlPort}`).replace(/Database=[^;]*/i, `Database=${db}`);
  if (!connection.includes(`Database=${db}`)) throw new Error('Cannot isolate test database');
  const env = { ...process.env, ConnectionStrings__DefaultConnection: connection, DOTNET_NOLOGO: '1' };
  // Create it explicitly so cleanup is safe even if migration fails halfway through.
  sql(`CREATE DATABASE [${db}];`, 'master');
  created = true;
  run(dotnet, ['ef', 'database', 'update', '--project', project, '--startup-project', project], { env });
  // Reapplying migrations must not duplicate seed data or fail.
  run(dotnet, ['ef', 'database', 'update', '--no-build', '--project', project, '--startup-project', project], { env });
  sql(`
INSERT INTO Doctors (Id, Name, IsActive) VALUES ('${active}', 'Integration Active', 1), ('${hidden}', 'Integration Hidden', 0), ('${unlinked}', 'Integration Unlinked', 1);
INSERT INTO Services (Id, Name, Price, IsStartingPrice, DurationMinutes, IsActive) VALUES ('${service}', 'Integration Service', 100, 0, 60, 1), ('${hiddenService}', 'Integration Hidden Service', 100, 0, 60, 0);
INSERT INTO DoctorServices (DoctorId, ServiceId) VALUES ('${active}', '${service}'), ('${hidden}', '${service}'), ('${active}', '${hiddenService}');
INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES ('${interval}', '${active}', '2099-01-01', '09:00:00', '10:30:00');
`);
  // Check relational constraints independently of the API.
  sql(`
BEGIN TRY
  INSERT INTO DoctorServices (DoctorId, ServiceId) VALUES ('${active}', '${service}');
  THROW 51000, 'Duplicate doctor-service link accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
END CATCH;
BEGIN TRY
  INSERT INTO DoctorServices (DoctorId, ServiceId) VALUES ('${id()}', '${service}');
  THROW 51000, 'Missing doctor accepted', 1;
END TRY
BEGIN CATCH
  IF ERROR_NUMBER() <> 547 THROW;
END CATCH;
`);
  // Invalid or empty intervals cannot be written.
  for (const times of [['10:00', '10:00'], ['11:00', '10:00']]) {
    assert.throws(() => sql(`INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime)
      VALUES ('${id()}', '${active}', '2099-01-05', '${times[0]}', '${times[1]}');`));
  }
  // Multi-row operations must reject overlaps atomically, while adjacent intervals are valid.
  assert.throws(() => sql(`INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES
    ('${id()}', '${active}', '2099-01-02', '09:00', '10:00'),
    ('${id()}', '${active}', '2099-01-02', '09:30', '10:30');`));
  sql(`IF EXISTS (SELECT 1 FROM DoctorWorkIntervals WHERE DoctorId='${active}' AND Date='2099-01-02')
      THROW 51000, 'Multi-row rejection was not atomic', 1;
    INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES
      ('${id()}', '${active}', '2099-01-03', '09:00', '10:00'),
      ('${id()}', '${active}', '2099-01-03', '10:00', '11:00');`);
  assert.throws(() => sql(`INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime)
    VALUES ('${id()}', '${active}', '2099-01-03', '09:30', '10:30');`));
  assert.throws(() => sql(`UPDATE DoctorWorkIntervals SET StartTime='09:30'
    WHERE DoctorId='${active}' AND Date='2099-01-03' AND StartTime='10:00';`));
  // Two separate connections contend for overlapping ranges; only one may commit.
  const first = sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN;
    INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES ('${id()}', '${active}', '2099-01-04', '09:00', '10:00');
    WAITFOR DELAY '00:00:02'; COMMIT;`);
  await delay(250);
  const second = sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN;
    INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES ('${id()}', '${active}', '2099-01-04', '09:30', '10:30');
    COMMIT;`);
  const races = await Promise.allSettled([first, second]);
  assert.equal(races.filter(x => x.status === 'fulfilled').length, 1, 'one concurrent interval must commit');
  sql(`IF (SELECT COUNT(*) FROM DoctorWorkIntervals WHERE DoctorId='${active}' AND Date='2099-01-04') <> 1
    THROW 51000, 'Concurrent overlap persisted', 1;`);
  apiPort = await port();
  server = spawn(dotnet, ['run', '--project', project, '--no-build', '--no-launch-profile'], {
    cwd: root, env: { ...env, ASPNETCORE_URLS: `http://127.0.0.1:${apiPort}`, ASPNETCORE_ENVIRONMENT: 'Development' }, stdio: 'ignore'
  });
  let ready = false;
  for (let i = 0; i < 80; i++) {
    if (server.exitCode !== null) throw new Error(`API exited with ${server.exitCode}`);
    try { const res = await fetch(`http://127.0.0.1:${apiPort}/api/ping`); if (res.ok) { ready = true; break; } } catch { /* starting */ }
    await delay(250);
  }
  if (!ready) throw new Error('API did not become ready');
  const list = await request(`/api/doctors?serviceId=${service}`);
  assert.deepEqual(list.filter(x => [active, hidden, unlinked].includes(x.id)).map(x => x.id), [active]);
  assert.deepEqual(await request(`/api/doctors?serviceId=${hiddenService}`), []);
  assert.deepEqual(await request(`/api/doctors?serviceId=${id()}`), []);
  await request('/api/doctors?serviceId=invalid', 400);
  const path = (d = active, s = service, date = '2099-01-01') => `/api/slots?doctorId=${d}&serviceId=${s}&date=${date}`;
  const slots = await request(path());
  assert.equal(slots.timeZone, 'Asia/Novosibirsk');
  assert.equal(slots.availabilityScope, 'scheduleAndBookings');
  assert.deepEqual(slots.slots.map(s => [s.startAt, s.endAt]), [
    ['2099-01-01T09:00:00+07:00', '2099-01-01T10:00:00+07:00'],
    ['2099-01-01T09:15:00+07:00', '2099-01-01T10:15:00+07:00'],
    ['2099-01-01T09:30:00+07:00', '2099-01-01T10:30:00+07:00']
  ]);
  for (const url of [path(hidden), path(unlinked), path(active, hiddenService), path(active, service, '2099-01-02')]) assert.deepEqual((await request(url)).slots, []);
  for (const url of ['/api/slots', path('invalid'), path(active, service, 'bad-date')]) await request(url, 400);
  // Synthetic appointments exercise status semantics and half-open interval boundaries.
  sql(`
INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES
 ('${id()}', '${active}', '2099-02-01', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-02-02', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-03-01', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-03-02', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-03-03', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-04-01', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-04-02', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-04-03', '09:00', '11:00'),
 ('${id()}', '${active}', '2099-04-04', '09:00', '11:00');
INSERT INTO Bookings (Id, DoctorId, ServiceId, StartAtUtc, EndAtUtc, PatientName, PatientPhone, Status) VALUES
 ('${id()}', '${active}', '${service}', '2099-03-01T03:00:00+00:00', '2099-03-01T04:00:00+00:00', 'Test Patient', '+70000000000', 2),
 ('${id()}', '${active}', '${service}', '2099-03-02T03:00:00+00:00', '2099-03-02T04:00:00+00:00', 'Test Patient', '+70000000000', 2),
 ('${id()}', '${active}', '${service}', '2099-03-03T03:00:00+00:00', '2099-03-03T04:00:00+00:00', 'Test Patient', '+70000000000', 3);
`);
  const writeBooking = (bookingId, date, start, end, status = 2) => `
INSERT INTO Bookings (Id, DoctorId, ServiceId, StartAtUtc, EndAtUtc, PatientName, PatientPhone, Status)
VALUES ('${bookingId}', '${active}', '${service}', '${date}T${start}:00+00:00', '${date}T${end}:00+00:00', 'Test Patient', '+70000000000', ${status});`;
  const firstConflict = id(), secondConflict = id();
  assert.throws(() => sql(`INSERT INTO Bookings (Id, DoctorId, ServiceId, StartAtUtc, EndAtUtc, PatientName, PatientPhone, Status) VALUES
    ('${firstConflict}', '${active}', '${service}', '2099-04-01T02:00:00+00:00', '2099-04-01T03:00:00+00:00', 'Test Patient', '+70000000000', 2),
    ('${secondConflict}', '${active}', '${service}', '2099-04-01T02:30:00+00:00', '2099-04-01T03:30:00+00:00', 'Test Patient', '+70000000000', 2);`));
  sql(`IF EXISTS (SELECT 1 FROM Bookings WHERE Id IN ('${firstConflict}', '${secondConflict}')) THROW 51000, 'Multi-row booking rejection not atomic', 1;`);
  const confirmed = id(), cancelled = id(), adjacent = id();
  sql(writeBooking(confirmed, '2099-04-02', '02:00', '03:00') + writeBooking(adjacent, '2099-04-02', '03:00', '04:00') + writeBooking(cancelled, '2099-04-02', '02:30', '03:30', 3));
  assert.throws(() => sql(`UPDATE Bookings SET Status=2 WHERE Id='${cancelled}';`), 'reactivation must reject overlap');
  assert.throws(() => sql(`UPDATE Bookings SET StartAtUtc='2099-04-02T02:30:00+00:00' WHERE Id='${adjacent}';`), 'update must reject overlap');
  assert.throws(() => sql(writeBooking(id(), '2099-04-03', '02:00', '02:00')), 'zero duration is invalid');
  const raceSql = await Promise.allSettled([
    sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN; ${writeBooking(id(), '2099-04-04', '02:00', '03:00')} WAITFOR DELAY '00:00:02'; COMMIT;`),
    sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN; ${writeBooking(id(), '2099-04-04', '02:30', '03:30')} COMMIT;`)
  ]);
  assert.equal(raceSql.filter(x => x.status === 'fulfilled').length, 1, 'direct SQL concurrency must preserve booking invariant');
  sql(`IF (SELECT COUNT(*) FROM Bookings WHERE DoctorId='${active}' AND StartAtUtc >= '2099-04-04T00:00:00+00:00' AND StartAtUtc < '2099-04-05T00:00:00+00:00' AND Status=2) <> 1 THROW 51000, 'Concurrent direct SQL overlap persisted', 1;`);
  for (const date of ['2099-03-01', '2099-03-02']) {
    const starts = (await request(path(active, service, date))).slots.map(x => x.startAt);
    assert.deepEqual(starts, [`${date}T09:00:00+07:00`], 'active booking hides all overlapping slots but permits adjacent interval');
  }
  assert.equal((await request(path(active, service, '2099-03-03'))).slots.length, 5, 'cancelled booking must not block');

  const booking = (date, time, overrides = {}) => ({
    doctorId: active, serviceId: service, startAt: `${date}T${time}:00+07:00`,
    patientName: 'Test Patient', patientPhone: '+70000000000', ...overrides
  });
  async function post(data, key = id()) {
    const headers = { 'content-type': 'application/json' };
    if (key !== null) headers['Idempotency-Key'] = key;
    return fetch(`http://127.0.0.1:${apiPort}/api/bookings`, {
      method: 'POST', headers, body: JSON.stringify(data)
    });
  }
  const createdBooking = await post(booking('2099-02-01', '09:00'));
  assert.equal(createdBooking.status, 201);
  const booked = await createdBooking.json();
  assert.equal(booked.doctorId, active);
  assert.equal(booked.serviceId, service);
  assert.equal(booked.status, 'Confirmed');
  assert.equal('patientName' in booked || 'patientPhone' in booked, false, 'response must omit patient contact details');
  assert.equal(new Date(booked.endAtUtc) - new Date(booked.startAtUtc), 60 * 60 * 1000);
  assert.equal((await post(booking('2099-02-01', '09:30'))).status, 409, 'overlapping appointment must conflict');
  assert.equal((await post(booking('2099-02-01', '10:00'))).status, 201, 'adjacent appointment must be accepted');
  assert.equal((await post(booking('2099-02-01', '11:00'))).status, 409, 'appointment must fit schedule');
  assert.equal((await post(booking('2099-02-01', '09:07'))).status, 400, 'start must follow grid');
  assert.equal((await post(booking('2099-02-01', '09:00', {startAt: '2099-02-01T09:00:00+06:00'}))).status, 400, 'offset must match clinic timezone');
  assert.equal((await post(booking('2099-02-01', '09:00', {patientName: '   '}))).status, 400);
  assert.equal((await post(booking('2099-02-01', '09:00', {patientName: 'a'.repeat(151)}))).status, 400);
  assert.equal((await post(booking('2099-02-01', '09:00', {patientPhone: '1'.repeat(33)}))).status, 400);
  assert.equal((await post(booking('2099-02-01', '09:00', {doctorId: unlinked}))).status, 409);
  assert.equal((await post(booking('2099-02-01', '09:00', {serviceId: hiddenService}))).status, 409);
  assert.deepEqual((await request(path(active, service, '2099-02-01'))).slots, []);

  const simultaneous = await Promise.all([
    post(booking('2099-02-02', '09:00')),
    post(booking('2099-02-02', '09:00'))
  ]);
  assert.equal(simultaneous.filter(x => x.status === 201).length, 1, 'exactly one concurrent booking must succeed');
  assert.ok(simultaneous.every(x => [201, 409, 503].includes(x.status)), 'conflict must be rejected');
  sql(`IF (SELECT COUNT(*) FROM Bookings WHERE DoctorId='${active}' AND StartAtUtc='2099-02-02T02:00:00+00:00' AND Status = 2) <> 1
    THROW 51000, 'Concurrent bookings were persisted twice', 1;`);
  // Direct SQL writes must also require one interval covering the entire booking.
  assert.throws(() => sql(writeBooking(id(), '2099-06-01', '02:00', '03:00')), 'direct booking outside schedule must fail');
  sql(`INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime)
       VALUES ('${id()}', '${active}', '2099-06-02', '23:00', '23:59');`);
  assert.throws(() => sql(`INSERT INTO Bookings (Id, DoctorId, ServiceId, StartAtUtc, EndAtUtc, PatientName, PatientPhone, Status)
    VALUES ('${id()}', '${active}', '${service}', '2099-06-02T16:30:00+00:00', '2099-06-02T17:30:00+00:00', 'Test Patient', '+70000000000', 2);`), 'overnight booking must not escape coverage check');
  // Schedule mutation cannot remove the single interval covering a confirmed appointment.
  const scheduleFixtures = Array.from({length: 8}, id);
  sql(`INSERT INTO DoctorWorkIntervals (Id, DoctorId, Date, StartTime, EndTime) VALUES
    ${scheduleFixtures.map((value, i) => `('${value}', '${active}', '2099-05-0${i + 1}', '09:00', '11:00')`).join(',')};`);
  assert.equal((await post(booking('2099-05-01', '09:00'))).status, 201);
  const guarded = scheduleFixtures[0], untouched = scheduleFixtures[1];
  for (const change of [
    `DELETE FROM DoctorWorkIntervals WHERE Id='${guarded}'`,
    `UPDATE DoctorWorkIntervals SET StartTime='09:15' WHERE Id='${guarded}'`,
    `UPDATE DoctorWorkIntervals SET EndTime='09:45' WHERE Id='${guarded}'`,
    `UPDATE DoctorWorkIntervals SET Date='2099-05-09' WHERE Id='${guarded}'`,
    `UPDATE DoctorWorkIntervals SET DoctorId='${unlinked}' WHERE Id='${guarded}'`,
    `UPDATE DoctorWorkIntervals SET EndTime='09:30' WHERE Id IN ('${guarded}', '${untouched}')`,
    `DELETE FROM DoctorWorkIntervals WHERE Id IN ('${guarded}', '${untouched}')`
  ]) assert.throws(() => sql(change), 'schedule operation must preserve confirmed booking');
  sql(`IF NOT EXISTS (SELECT 1 FROM DoctorWorkIntervals WHERE Id='${guarded}' AND Date='2099-05-01' AND StartTime='09:00' AND EndTime='11:00' AND DoctorId='${active}')
      OR NOT EXISTS (SELECT 1 FROM DoctorWorkIntervals WHERE Id='${untouched}' AND EndTime='11:00')
      THROW 51000, 'Schedule operation or multi-row rollback failed', 1;
    UPDATE DoctorWorkIntervals SET EndTime='10:00' WHERE Id='${guarded}';`);
  // Cancelled records do not prevent deleting their interval.
  const cancelBooking = id();
  sql(writeBooking(cancelBooking, '2099-05-02', '02:00', '03:00', 3) + `DELETE FROM DoctorWorkIntervals WHERE Id='${untouched}';`);

  function assertCovered() {
    sql(`IF EXISTS (
      SELECT 1 FROM Bookings b WHERE b.Status=2 AND NOT EXISTS (
        SELECT 1 FROM DoctorWorkIntervals i WHERE i.DoctorId=b.DoctorId
         AND i.Date=CONVERT(date, SWITCHOFFSET(b.StartAtUtc, '+07:00'))
         AND i.Date=CONVERT(date, SWITCHOFFSET(b.EndAtUtc, '+07:00'))
         AND i.StartTime <= CONVERT(time, SWITCHOFFSET(b.StartAtUtc, '+07:00'))
         AND i.EndTime >= CONVERT(time, SWITCHOFFSET(b.EndAtUtc, '+07:00'))))
      THROW 51000, 'Confirmed booking without schedule coverage', 1;`);
  }
  // Compete through separate API and SQL connections in both start orders. The
  // final invariant matters independently of which transaction obtains the lock.
  for (const [index, mutation, scheduleFirst] of [
    [2, 'shrink', true], [3, 'delete', true], [4, 'shrink', false], [5, 'delete', false]
  ]) {
    const date = `2099-05-0${index + 1}`, intervalId = scheduleFixtures[index];
    const change = mutation === 'shrink' ? `UPDATE DoctorWorkIntervals SET EndTime='09:30' WHERE Id='${intervalId}'` : `DELETE FROM DoctorWorkIntervals WHERE Id='${intervalId}'`;
    let updatePromise, apiPromise;
    if (scheduleFirst) {
      updatePromise = sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN; ${change}; WAITFOR DELAY '00:00:02'; COMMIT;`);
      await delay(350);
      apiPromise = post(booking(date, '09:00'));
    } else {
      apiPromise = post(booking(date, '09:00'));
      await delay(10);
      updatePromise = sqlAsync(`SET XACT_ABORT ON; BEGIN TRAN; ${change}; COMMIT;`);
    }
    const [apiResult, mutationResult] = await Promise.allSettled([apiPromise, updatePromise]);
    assert.equal(apiResult.status, 'fulfilled', 'booking request must complete');
    assert.ok([201, 409, 503].includes(apiResult.value.status), `unexpected booking status ${apiResult.value.status}`);
    if (apiResult.value.status === 201) assert.equal(mutationResult.status, 'rejected', 'schedule change must fail after confirmed booking');
    assertCovered();
  }
  assertCovered();
  // Idempotency uses immutable snapshots and binds a key to the normalized payload.
  const retryDoctor = id();
  sql(`INSERT INTO Doctors (Id,Name,IsActive) VALUES ('${retryDoctor}','Retry Doctor',1);
    INSERT INTO DoctorServices (DoctorId,ServiceId) VALUES ('${retryDoctor}','${service}');
    INSERT INTO DoctorWorkIntervals (Id,DoctorId,Date,StartTime,EndTime) VALUES
      ('${id()}','${active}','2099-07-01','09:00','12:00'),
      ('${id()}','${active}','2099-07-02','09:00','12:00'),
      ('${id()}','${active}','2099-07-03','09:00','12:00'),
      ('${id()}','${retryDoctor}','2099-07-03','09:00','12:00'),
      ('${id()}','${active}','2099-07-04','09:00','12:00'),
      ('${id()}','${active}','2099-07-05','09:00','12:00');`);
  const missingKeyRequest = booking('2099-07-01', '09:00');
  assert.equal((await post(missingKeyRequest, null)).status, 400, 'key is required');
  for (const badKey of ['', 'not-a-uuid', '00000000-0000-0000-0000-000000000000'])
    assert.equal((await post(missingKeyRequest, badKey)).status, 400, 'key must be a nonempty UUID');

  const replayKey = id(), replayRequest = booking('2099-07-01', '09:00');
  const original = await post(replayRequest, replayKey);
  assert.equal(original.status, 201);
  const originalBody = await original.json();
  const replay = await post({...replayRequest, patientName: `  ${replayRequest.patientName}  `}, replayKey);
  assert.equal(replay.status, 201);
  assert.deepEqual(await replay.json(), originalBody, 'same normalized request returns original snapshot');
  assert.equal((await post({...replayRequest, patientPhone: '+79999999999'}, replayKey)).status, 409, 'changed payload conflicts');
  sql(`UPDATE Bookings SET Status=3 WHERE Id='${originalBody.id}';`);
  const afterCancellation = await post(replayRequest, replayKey);
  assert.equal(afterCancellation.status, 201);
  assert.deepEqual(await afterCancellation.json(), originalBody, 'retry after cancellation returns original result');
  sql(`IF (SELECT COUNT(*) FROM BookingIdempotencies WHERE [Key]='${replayKey}') <> 1 THROW 51000, 'Missing idempotency record', 1;`);

  // Simulate a response the client never reads after the server committed it.
  const lostKey = id(), lostRequest = booking('2099-07-02', '09:00');
  const lostResponse = await post(lostRequest, lostKey);
  assert.equal(lostResponse.status, 201);
  await lostResponse.body?.cancel();
  const recovered = await post(lostRequest, lostKey);
  assert.equal(recovered.status, 201);
  const recoveredBody = await recovered.json();
  const recoveredAgain = await post(lostRequest, lostKey);
  assert.deepEqual(await recoveredAgain.json(), recoveredBody, 'lost response can be recovered');
  sql(`IF (SELECT COUNT(*) FROM Bookings WHERE Id='${recoveredBody.id}') <> 1 THROW 51000, 'Lost response created extra booking', 1;`);

  // Identical simultaneous requests with one key replay exactly one result.
  const parallelKey = id(), parallelRequest = booking('2099-07-03', '09:00');
  const sameKeyResponses = await Promise.all([post(parallelRequest, parallelKey), post(parallelRequest, parallelKey)]);
  assert.deepEqual(sameKeyResponses.map(x => x.status), [201, 201]);
  const sameKeyBodies = await Promise.all(sameKeyResponses.map(x => x.json()));
  assert.deepEqual(sameKeyBodies[0], sameKeyBodies[1]);
  sql(`IF (SELECT COUNT(*) FROM BookingIdempotencies WHERE [Key]='${parallelKey}') <> 1 THROW 51000, 'Concurrent key duplicated', 1;`);

  // One key racing with different doctors and payloads must choose only one payload.
  const conflictKey = id();
  const differentPayloads = await Promise.all([
    post(booking('2099-07-03', '10:00'), conflictKey),
    post(booking('2099-07-03', '10:00', {doctorId: retryDoctor}), conflictKey)
  ]);
  assert.deepEqual(differentPayloads.map(x => x.status).sort(), [201, 409]);
  sql(`IF (SELECT COUNT(*) FROM BookingIdempotencies WHERE [Key]='${conflictKey}') <> 1 THROW 51000, 'Race with different payloads produced multiple keys', 1;`);

  // Snapshot records are immutable; the linked booking cannot be deleted while referenced.
  assert.throws(() => sql(`UPDATE BookingIdempotencies SET OriginalStatus='Changed' WHERE [Key]='${replayKey}';`));
  assert.throws(() => sql(`DELETE FROM BookingIdempotencies WHERE [Key]='${replayKey}';`));
  assert.throws(() => sql(`DELETE FROM Bookings WHERE Id='${originalBody.id}';`));

  // Simulate a database failure inside the transaction and verify the key isn't consumed.
  const failureKey = id(), failureRequest = booking('2099-07-05', '09:00');
  sql(`CREATE TRIGGER TR_TestFailure ON Bookings AFTER INSERT AS THROW 51001, 'synthetic failure', 1;`);
  assert.equal((await post(failureRequest, failureKey)).status, 503);
  sql(`DROP TRIGGER TR_TestFailure;
    IF EXISTS (SELECT 1 FROM BookingIdempotencies WHERE [Key]='${failureKey}') THROW 51000, 'Failed transaction consumed key', 1;
    IF EXISTS (SELECT 1 FROM Bookings WHERE DoctorId='${active}' AND StartAtUtc='2099-07-05T02:00:00+00:00') THROW 51000, 'Failed transaction persisted booking', 1;`);
  assert.equal((await post(failureRequest, failureKey)).status, 201, 'key can be retried after rollback');

  // A conflict must not reserve its key: retrying that key with a valid payload succeeds.
  const rollbackKey = id();
  assert.equal((await post(booking('2099-07-01', '12:00'), rollbackKey)).status, 409);
  sql(`IF EXISTS (SELECT 1 FROM BookingIdempotencies WHERE [Key]='${rollbackKey}') THROW 51000, 'Rejected request consumed key', 1;`);
  assert.equal((await post(booking('2099-07-04', '09:00'), rollbackKey)).status, 201);

  console.log('Integration checks passed: migrations, doctors, scheduling, booking validation, availability and concurrency.');
} catch (error) {
  failed = true;
  // Avoid printing child-process environments or connection strings.
  console.error('Integration checks failed:', error.message);
  if (error.stdout) console.error(String(error.stdout).replace(/Password=[^;\s]*/gi, 'Password=[redacted]'));
  if (error.stderr) console.error(String(error.stderr).replace(/Password=[^;\s]*/gi, 'Password=[redacted]'));
} finally {
  if (server && server.exitCode === null) { server.kill('SIGTERM'); await Promise.race([new Promise(resolve => server.once('exit', resolve)), delay(3000)]); }
  if (created) {
    try { sql(`ALTER DATABASE [${db}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [${db}];`, 'master'); }
    catch { failed = true; console.error(`Could not remove disposable database ${db}; remove it manually.`); }
  }
}
if (failed) process.exitCode = 1;
