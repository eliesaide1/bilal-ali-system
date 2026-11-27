import { setLang, useLang } from '../shared/i18n'
import BA_BUTTON from './BA_BUTTON'

// Switches the whole interface between English and Arabic.
// The button shows the language you would switch to, written in that language.
export default function BA_LANG_SWITCH({ className = '' }: { className?: string }) {
  const lang = useLang()
  return (
    <BA_BUTTON variant="ghost" size="small" className={className} onClick={() => setLang(lang === 'ar' ? 'en' : 'ar')} lang={lang === 'ar' ? 'en' : 'ar'}>
      {lang === 'ar' ? 'English' : 'العربية'}
    </BA_BUTTON>
  )
}
