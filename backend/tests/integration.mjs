// Runs catalog checks against a disposable database on the Compose SQL Server.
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
let server;
let created = false;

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

try {
  const config = JSON.parse(run('docker', ['compose', 'config', '--format', 'json']));
  const source = config.services.backend.environment.ConnectionStrings__DefaultConnection;
  const port = config.services.mssql.ports.find(item => item.target === 1433).published;
  const connection = source.replace(/Server=mssql,1433/i, `Server=127.0.0.1,${port}`)
    .replace(/Database=[^;]*/i, `Database=${database}`);
  if (!connection.includes(`Database=${database}`) || !connection.includes(`Server=127.0.0.1,${port}`)) {
    throw new Error('Cannot isolate the test database and SQL Server');
  }
  const env = { ...process.env, ConnectionStrings__DefaultConnection: connection, DOTNET_NOLOGO: '1' };
  sql(`CREATE DATABASE [${database}];`, 'master');
  created = true;
  const ef = ['tool', 'run', 'dotnet-ef', 'database', 'update', '--project', project, '--startup-project', project];
  run(dotnet, ef, { env });
  run(dotnet, ef, { env });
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
  server = spawn(dotnet, ['run', '--project', project, '--no-build', '--no-launch-profile'], {
    cwd: root, env: { ...env, ASPNETCORE_URLS: `http://127.0.0.1:${apiPort}`, ASPNETCORE_ENVIRONMENT: 'Development' }, stdio: 'ignore'
  });
  let response;
  for (let i = 0; i < 80; i++) {
    if (server.exitCode !== null) throw new Error(`API exited with ${server.exitCode}`);
    try { response = await fetch(`http://127.0.0.1:${apiPort}/api/doctors?serviceId=${service}`); break; } catch { await delay(250); }
  }
  if (!response) throw new Error('API did not become ready');
  assert.equal(response.status, 200);
  const doctors = await response.json();
  assert.deepEqual(doctors.map(doctor => [doctor.id, doctor.durationMinutes]), [[active, 45]]);
  assert.equal((await fetch(`http://127.0.0.1:${apiPort}/api/doctors?serviceId=${randomUUID()}`)).status, 404);
  assert.equal((await fetch(`http://127.0.0.1:${apiPort}/api/doctors?serviceId=invalid`)).status, 400);
  console.log('Catalog integration checks passed.');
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
