import type { ReactNode } from 'react'

// Screen title on the left, with any controls passed as children on the right.
export default function BA_PAGE_HEADER({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="page-head">
      <h2>{title}</h2>
      {children}
    </div>
  )
}
