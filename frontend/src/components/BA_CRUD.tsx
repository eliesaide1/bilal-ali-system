import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import { money, toCents } from '../shared/helpers'
import { t } from '../shared/i18n'
import type { CrudService } from '../shared/types'
import BA_BUTTON from './BA_BUTTON'
import BA_INPUT from './BA_INPUT'
import BA_MODAL from './BA_MODAL'
import BA_TABLE from './BA_TABLE'
import type { TableCell } from './BA_TABLE'
import BA_PAGE_HEADER from './BA_PAGE_HEADER'
import BA_FORM_ACTIONS from './BA_FORM_ACTIONS'

export type CrudFieldType = 'text' | 'textarea' | 'int' | 'money' | 'bool'

export interface CrudField {
  key: string
  label: string // a key from shared/i18n
  type: CrudFieldType
  required?: boolean
  ownerOnly?: boolean // hidden from staff
}

interface Props<T> {
  title: string
  service: CrudService<T>
  fields: CrudField[]
  canEdit: boolean
  isOwner: boolean
  rowClass?: (row: T) => string
}

interface FormState {
  _id?: string
  values: Record<string, string | boolean>
}

const INPUT_TYPE: Record<CrudFieldType, string> = { text: 'text', textarea: 'textarea', bool: 'checkbox', int: 'number', money: 'number' }

// Generic list + add/edit form, used for stylists, services, products and clients.
export default function BA_CRUD<T extends { _id: string; name: string; phone?: string }>({ title, service, fields, canEdit, isOwner, rowClass }: Props<T>) {
  const [rows, setRows] = useState<T[]>([])
  const [form, setForm] = useState<FormState | null>(null)
  const [search, setSearch] = useState('')
  const shown = fields.filter((f) => isOwner || !f.ownerOnly)
  const valueOf = (row: T, key: string) => (row as Record<string, unknown>)[key]

  const load = () => service.list().then(setRows).catch(() => {})
  useEffect(() => {
    load()
  }, [service])

  function open(row?: T) {
    const values: FormState['values'] = {}
    for (const fd of shown) {
      const v = row ? valueOf(row, fd.key) : undefined
      if (fd.type === 'money') values[fd.key] = typeof v === 'number' ? (v / 100).toFixed(2) : ''
      else if (fd.type === 'bool') values[fd.key] = row ? !!v : true
      else values[fd.key] = v == null ? '' : String(v)
    }
    setForm({ _id: row?._id, values })
  }

  const setValue = (key: string, value: string | boolean) => setForm((f) => f && { ...f, values: { ...f.values, [key]: value } })

  async function save(e: FormEvent) {
    e.preventDefault()
    if (!form) return
    const body: Record<string, unknown> = {}
    for (const fd of shown) {
      const v = form.values[fd.key]
      body[fd.key] = fd.type === 'money' ? toCents(String(v)) : fd.type === 'int' ? parseInt(String(v) || '0', 10) : v
    }
    try {
      await (form._id ? service.update(form._id, body) : service.create(body))
      setForm(null)
      load()
    } catch {
      // BA_ALERT already showed the backend error; keep the form open.
    }
  }

  function cell(row: T, fd: CrudField): TableCell {
    const v = valueOf(row, fd.key)
    if (fd.type === 'money') return money(Number(v))
    if (fd.type === 'bool') return v ? t('yes') : t('no')
    return v == null ? '' : String(v)
  }

  const q = search.trim().toLowerCase()
  const visible = q ? rows.filter((r) => `${r.name} ${r.phone || ''}`.toLowerCase().includes(q)) : rows

  return (
    <section>
      <BA_PAGE_HEADER title={title}>
        <BA_INPUT className="search" placeholder={t('search')} value={search} onChange={(e) => setSearch(e.target.value)} aria-label={t('search')} />
        {canEdit && <BA_BUTTON onClick={() => open()}>{t('add')}</BA_BUTTON>}
      </BA_PAGE_HEADER>

      <BA_TABLE
        head={[...shown.map((f) => t(f.label)), ...(canEdit ? [''] : [])]}
        rows={visible.map((row) => {
          const cells: TableCell[] = shown.map((f) => cell(row, f))
          if (canEdit) {
            cells.push({
              className: 'actions',
              content: (
                <BA_BUTTON size="small" onClick={() => open(row)}>
                  {t('edit')}
                </BA_BUTTON>
              ),
            })
          }
          return { key: row._id, className: rowClass?.(row), cells }
        })}
      />

      {form && (
        <BA_MODAL title={`${form._id ? t('editTitle') : t('addTitle')}: ${title}`} onClose={() => setForm(null)}>
          <form onSubmit={save} className="form">
            {shown.map((fd) =>
              fd.type === 'bool' ? (
                <BA_INPUT key={fd.key} type="checkbox" label={t(fd.label)} checked={!!form.values[fd.key]} onChange={(e) => setValue(fd.key, e.target.checked)} />
              ) : (
                <BA_INPUT
                  key={fd.key}
                  type={INPUT_TYPE[fd.type]}
                  label={t(fd.label)}
                  required={fd.required}
                  min={fd.type === 'int' || fd.type === 'money' ? 0 : undefined}
                  step={fd.type === 'money' ? '0.01' : fd.type === 'int' ? '1' : undefined}
                  value={String(form.values[fd.key] ?? '')}
                  onChange={(e) => setValue(fd.key, e.target.value)}
                />
              ),
            )}
            <BA_FORM_ACTIONS onCancel={() => setForm(null)} />
          </form>
        </BA_MODAL>
      )}
    </section>
  )
}
