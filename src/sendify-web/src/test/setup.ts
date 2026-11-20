import '@testing-library/jest-dom/vitest'
import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'

localStorage.setItem('sendify.locale', 'en')
localStorage.removeItem('sendify.theme')

afterEach(() => {
  cleanup()
})
