import { readdirSync, readFileSync } from 'node:fs'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const localesRoot = join(dirname(fileURLToPath(import.meta.url)), '..', 'public', 'locales')

function flatten(value, prefix = '') {
  if (value === null || typeof value !== 'object' || Array.isArray(value)) {
    return [prefix]
  }

  return Object.entries(value).flatMap(([key, child]) => {
    const next = prefix ? `${prefix}.${key}` : key
    return flatten(child, next)
  })
}

function readKeys(language) {
  const file = join(localesRoot, language, 'translation.json')
  const data = JSON.parse(readFileSync(file, 'utf8'))
  return flatten(data).sort()
}

const english = readKeys('en')
let failed = false

const languages = readdirSync(localesRoot, { withFileTypes: true })
  .filter((entry) => entry.isDirectory() && entry.name !== 'en')
  .map((entry) => entry.name)
  .sort()

for (const language of languages) {
  const keys = new Set(readKeys(language))
  const missing = english.filter((key) => !keys.has(key))
  const extra = [...keys].filter((key) => !english.includes(key))

  if (missing.length > 0) {
    console.error(`${language} is missing keys: ${missing.join(', ')}`)
    failed = true
  }

  if (extra.length > 0) {
    console.error(`${language} has keys that are not in en: ${extra.join(', ')}`)
    failed = true
  }
}

if (failed) {
  process.exit(1)
}
