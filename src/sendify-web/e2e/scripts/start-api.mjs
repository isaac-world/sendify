import { spawn } from 'node:child_process'
import { randomBytes } from 'node:crypto'
import { createWriteStream, existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs'
import { createConnection } from 'node:net'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const scriptDir = dirname(fileURLToPath(import.meta.url))
const webRoot = resolve(scriptDir, '../..')
const repoRoot = resolve(webRoot, '../..')
const logPath = resolve(webRoot, 'e2e/.otp-api.log')
const keyPath = resolve(webRoot, 'e2e/.dev-keys.json')
const secretKeys = ['SENDIFY_PHONE_ENCRYPTION_KEY', 'SENDIFY_PHONE_LOOKUP_KEY', 'SENDIFY_JWT_SIGNING_KEY']

function isProduction(value) {
  return value?.trim().toLowerCase() === 'production'
}

async function main() {
  if (isProduction(process.env.ASPNETCORE_ENVIRONMENT) || isProduction(process.env.DOTNET_ENVIRONMENT)) {
    throw new Error('The E2E API starter refuses to run when the environment is Production.')
  }

  await loadDotEnv()
  applyLocalDefaults()

  if (isProduction(process.env.ASPNETCORE_ENVIRONMENT) || isProduction(process.env.DOTNET_ENVIRONMENT)) {
    throw new Error('The E2E API starter refuses to run when the environment is Production.')
  }

  await assertPostgresReachable()

  mkdirSync(dirname(logPath), { recursive: true })
  const log = createWriteStream(logPath, { flags: 'w' })

  const child = spawn(
    'dotnet',
    ['run', '--project', 'src/Sendify.Api', '--launch-profile', 'http'],
    {
      cwd: repoRoot,
      env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Development',
        DOTNET_ENVIRONMENT: 'Development',
      },
      stdio: ['ignore', 'pipe', 'pipe'],
    },
  )

  process.stderr.write(`Sendify.Api E2E log: ${logPath}\n`)

  const write = (chunk) => {
    log.write(chunk)
  }

  child.stdout.on('data', write)
  child.stderr.on('data', write)

  const stop = (signal) => {
    if (!child.killed) {
      child.kill(signal)
    }
  }

  process.on('SIGINT', () => stop('SIGINT'))
  process.on('SIGTERM', () => stop('SIGTERM'))

  child.on('exit', (code, signal) => {
    log.end()
    if (code && code !== 0) {
      process.stderr.write(`Sendify.Api exited with code ${code}. See ${logPath}.\n`)
    }
    if (signal) {
      process.exit(1)
    }
    process.exit(code ?? 1)
  })
}

async function loadDotEnv() {
  const { existsSync, readFileSync } = await import('node:fs')
  const envPath = resolve(repoRoot, '.env')
  if (!existsSync(envPath)) {
    return
  }

  for (const rawLine of readFileSync(envPath, 'utf8').split(/\r?\n/)) {
    const line = rawLine.trim()
    if (line.length === 0 || line.startsWith('#')) {
      continue
    }

    const separator = line.indexOf('=')
    if (separator <= 0) {
      continue
    }

    const key = line.slice(0, separator).trim()
    let value = line.slice(separator + 1).trim()
    if ((value.startsWith('"') && value.endsWith('"')) || (value.startsWith("'") && value.endsWith("'"))) {
      value = value.slice(1, -1)
    }

    if (process.env[key] === undefined || process.env[key] === '') {
      process.env[key] = value
    }
  }
}

function applyLocalDefaults() {
  if (!process.env.ConnectionStrings__Default) {
    const user = process.env.POSTGRES_USER || 'sendify'
    const password = process.env.POSTGRES_PASSWORD || 'sendify'
    const database = process.env.POSTGRES_DB || 'sendify'
    const port = process.env.POSTGRES_PORT || '5432'
    process.env.ConnectionStrings__Default = `Host=localhost;Port=${port};Database=${database};Username=${user};Password=${password}`
  }

  const saved = readSavedKeys()
  const next = {}
  for (const key of secretKeys) {
    if (!process.env[key]) {
      process.env[key] = typeof saved[key] === 'string' && saved[key].length > 0
        ? saved[key]
        : randomBytes(32).toString('base64')
    }
    next[key] = process.env[key]
  }

  // Reuse the same local keys on the next run. A new key cannot decrypt phones already stored.
  writeFileSync(keyPath, `${JSON.stringify(next)}\n`, { mode: 0o600 })
}

function readSavedKeys() {
  if (!existsSync(keyPath)) {
    return {}
  }

  try {
    const parsed = JSON.parse(readFileSync(keyPath, 'utf8'))
    return parsed && typeof parsed === 'object' ? parsed : {}
  } catch {
    return {}
  }
}

function assertPostgresReachable() {
  const connection = process.env.ConnectionStrings__Default ?? ''
  const host = matchConnectionValue(connection, 'Host') ?? 'localhost'
  const port = Number(matchConnectionValue(connection, 'Port') ?? '5432')

  return new Promise((resolvePromise, reject) => {
    const socket = createConnection({ host, port })
    const timer = setTimeout(() => {
      socket.destroy()
      reject(new Error(`PostgreSQL did not accept connections on ${host}:${port}. Start it with docker compose up -d postgres.`))
    }, 5_000)

    socket.on('connect', () => {
      clearTimeout(timer)
      socket.end()
      resolvePromise()
    })
    socket.on('error', (error) => {
      clearTimeout(timer)
      reject(new Error(`PostgreSQL is not reachable on ${host}:${port}: ${error.message}`))
    })
  })
}

function matchConnectionValue(connection, key) {
  const match = connection.match(new RegExp(`${key}=([^;]+)`, 'i'))
  return match?.[1]
}

main().catch((error) => {
  console.error(error instanceof Error ? error.message : error)
  process.exit(1)
})
