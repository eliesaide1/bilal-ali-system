import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { UserService } from '../shared/sharedservice'
import { t } from '../shared/i18n'
import type { User } from '../shared/types'
import BA_BUTTON from '../components/BA_BUTTON'
import BA_INPUT from '../components/BA_INPUT'
import BA_SELECT from '../components/BA_SELECT'
import BA_MODAL from '../components/BA_MODAL'
import BA_TABLE from '../components/BA_TABLE'
import BA_PAGE_HEADER from '../components/BA_PAGE_HEADER'
import BA_FORM_ACTIONS from '../components/BA_FORM_ACTIONS'

interface UserForm {
  _id?: string
  name: string
  username: string
  password: string
  role: User['role']
  active: boolean
}

export default function UsersScreen({ me }: { me: User }) {
  const [rows, setRows] = useState<User[]>([])
  const [form, setForm] = useState<UserForm | null>(null)

  const load = () => UserService.list().then(setRows).catch(() => {})
  useEffect(() => {
    load()
  }, [])

  const open = (u?: User) => setForm(u ? { ...u, password: '' } : { name: '', username: '', password: '', role: 'staff', active: true })
  const patch = (changes: Partial<UserForm>) => setForm((f) => f && { ...f, ...changes })

  async function save(e: FormEvent) {
    e.preventDefault()
    if (!form) return
    try {
      await (form._id ? UserService.update(form._id, form) : UserService.create(form))
      setForm(null)
      load()
    } catch {
      // BA_ALERT already showed the backend error; keep the form open.
    }
  }

  return (
    <section>
      <BA_PAGE_HEADER title={t('tab.users')}>
        <BA_BUTTON onClick={() => open()}>{t('usr.add')}</BA_BUTTON>
      </BA_PAGE_HEADER>
      <p className="muted">{t('usr.note')}</p>
      <BA_TABLE
        head={[t('name'), t('auth.username'), t('usr.role'), t('active'), '']}
        rows={rows.map((u) => ({
          key: u._id,
          className: u.active ? '' : 'faded',
          cells: [
            u.name,
            u.username,
            t('role.' + u.role),
            u.active ? t('yes') : t('no'),
            {
              className: 'actions',
              content: (
                <BA_BUTTON size="small" onClick={() => open(u)}>
                  {t('edit')}
                </BA_BUTTON>
              ),
            },
          ],
        }))}
      />
      {form && (
        <BA_MODAL title={form._id ? t('usr.editTitle') : t('usr.addTitle')} onClose={() => setForm(null)}>
          <form className="form" onSubmit={save}>
            <BA_INPUT label={t('name')} required value={form.name} onChange={(e) => patch({ name: e.target.value })} />
            <BA_INPUT label={t('auth.username')} required value={form.username} onChange={(e) => patch({ username: e.target.value })} autoCapitalize="none" />
            <BA_INPUT
              type="password"
              label={form._id ? t('usr.newPassword') : t('auth.password8')}
              minLength={8}
              required={!form._id}
              value={form.password}
              onChange={(e) => patch({ password: e.target.value })}
              autoComplete="new-password"
            />
            <BA_SELECT
              label={t('usr.role')}
              value={form.role}
              onChange={(e) => patch({ role: e.target.value === 'owner' ? 'owner' : 'staff' })}
              disabled={form._id === me._id}
              options={[
                { value: 'staff', label: t('role.staff') },
                { value: 'owner', label: t('role.owner') },
              ]}
            />
            {form._id && form._id !== me._id && (
              <BA_INPUT type="checkbox" label={t('usr.activeCanLogin')} checked={form.active} onChange={(e) => patch({ active: e.target.checked })} />
            )}
            <BA_FORM_ACTIONS onCancel={() => setForm(null)} />
          </form>
        </BA_MODAL>
      )}
    </section>
  )
}
