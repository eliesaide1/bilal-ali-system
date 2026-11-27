import { useState } from 'react'
import type { ChangeEvent, FormEvent } from 'react'
import { AuthService } from '../shared/sharedservice'
import { SALON_NAME } from '../shared/config'
import { t } from '../shared/i18n'
import BA_LANG_SWITCH from '../components/BA_LANG_SWITCH'
import BA_BUTTON from '../components/BA_BUTTON'
import BA_INPUT from '../components/BA_INPUT'

interface Props {
  setup: boolean // true = no user exists yet, so create the owner account
  onDone: () => void
}

type AuthForm = { name: string; username: string; password: string }

export default function AuthScreen({ setup, onDone }: Props) {
  const [form, setForm] = useState<AuthForm>({ name: '', username: '', password: '' })
  const set = (key: keyof AuthForm) => (e: ChangeEvent<HTMLInputElement>) => setForm({ ...form, [key]: e.target.value })

  async function submit(e: FormEvent) {
    e.preventDefault()
    try {
      await (setup ? AuthService.setup(form) : AuthService.login(form))
      onDone()
    } catch {
      // BA_ALERT already showed the backend error.
    }
  }

  return (
    <div className="auth">
      <form className="form card" onSubmit={submit}>
        <h1>{SALON_NAME}</h1>
        <p className="muted">{setup ? t('auth.firstTime') : t('auth.loginToContinue')}</p>
        {setup && <BA_INPUT label={t('auth.yourName')} value={form.name} onChange={set('name')} required />}
        <BA_INPUT label={t('auth.username')} value={form.username} onChange={set('username')} required autoCapitalize="none" autoComplete="username" />
        <BA_INPUT
          type="password"
          label={setup ? t('auth.password8') : t('auth.password')}
          value={form.password}
          onChange={set('password')}
          required
          minLength={setup ? 8 : undefined}
          autoComplete={setup ? 'new-password' : 'current-password'}
        />
        <BA_BUTTON type="submit">{setup ? t('auth.createAccount') : t('auth.login')}</BA_BUTTON>
        <BA_LANG_SWITCH />
      </form>
    </div>
  )
}
