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
  assert.equal(slots.availabilityScope, 'scheduleOnly');
  assert.deepEqual(slots.slots.map(s => [s.startAt, s.endAt]), [
    ['2099-01-01T09:00:00+07:00', '2099-01-01T10:00:00+07:00'],
    ['2099-01-01T09:15:00+07:00', '2099-01-01T10:15:00+07:00'],
    ['2099-01-01T09:30:00+07:00', '2099-01-01T10:30:00+07:00']
  ]);
  for (const url of [path(hidden), path(unlinked), path(active, hiddenService), path(active, service, '2099-01-02')]) assert.deepEqual((await request(url)).slots, []);
  for (const url of ['/api/slots', path('invalid'), path(active, service, 'bad-date')]) await request(url, 400);
  console.log('Integration checks passed: migrations, doctor filtering, slot boundaries and invalid inputs.');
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
