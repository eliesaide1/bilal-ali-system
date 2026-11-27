// English and Arabic texts for the whole interface.
// Use t('key') anywhere. The app re-renders from the top when the language changes.
import { useSyncExternalStore } from 'react'

export type Lang = 'en' | 'ar'

const en = {
  // common
  save: 'Save',
  cancel: 'Cancel',
  close: 'Close',
  edit: 'Edit',
  add: '+ Add',
  addTitle: 'Add',
  editTitle: 'Edit',
  search: 'Search…',
  noMatches: 'No matches',
  yes: 'Yes',
  no: 'No',
  loading: 'Loading…',
  walkIn: 'Walk-in',
  logout: 'Log out',
  today: 'Today',
  nothingYet: 'Nothing here yet.',
  date: 'Date',
  to: 'to',
  dismiss: 'Dismiss',
  prevDay: 'Previous day',
  nextDay: 'Next day',
  name: 'Name',
  phone: 'Phone',
  notes: 'Notes',
  active: 'Active',
  client: 'Client',
  stylist: 'Stylist',
  subtotal: 'Subtotal',
  discount: 'Discount',
  total: 'Total',
  networkError: 'Cannot reach the server. Check the connection and try again.',
  requestFailed: 'Request failed ({status})',

  // tabs
  'tab.reservations': 'Reservations',
  'tab.checkout': 'Checkout',
  'tab.stylists': 'Stylists',
  'tab.clients': 'Clients',
  'tab.services': 'Services',
  'tab.products': 'Products',
  'tab.reports': 'Reports',
  'tab.users': 'Users',

  // login / setup
  'auth.firstTime': 'First time here: create the owner account.',
  'auth.loginToContinue': 'Log in to continue.',
  'auth.yourName': 'Your name',
  'auth.username': 'Username',
  'auth.password': 'Password',
  'auth.password8': 'Password (8+ characters)',
  'auth.createAccount': 'Create account',
  'auth.login': 'Log in',

  // reservations
  'res.allStylists': 'All stylists',
  'res.new': '+ New reservation',
  'res.newTitle': 'New reservation',
  'res.editTitle': 'Edit reservation',
  'res.addStylistFirst': 'Add a stylist first (Stylists tab) to start taking reservations.',
  'res.time': 'Time',
  'res.status': 'Status',
  'res.none': 'No reservations for this day.',
  'res.minutes': '{n} min',
  'res.checkout': 'Checkout',
  'res.noShow': 'No-show',
  'res.cancel': 'Cancel',
  'res.walkInNoRecord': 'Walk-in (no client record)',
  'res.newClient': '+ New client',
  'res.newClientName': 'New client name',
  'res.pickExisting': 'Pick existing',
  'res.noServices': 'No services yet (Services tab).',
  'res.confirmCancel': 'Cancel this reservation?',
  'res.confirmNoShow': 'Mark as no-show?',
  'res.filterByStylist': 'Filter by stylist',
  'status.booked': 'Booked',
  'status.done': 'Done',
  'status.cancelled': 'Cancelled',
  'status.no_show': 'No-show',

  // checkout
  'co.fromReservation': 'From reservation',
  'co.noServices': 'No services yet.',
  'co.noProducts': 'No products yet.',
  'co.inStock': '{n} in stock',
  'co.bill': 'Bill',
  'co.noStylist': 'None (products only)',
  'co.tapToAdd': 'Tap services and products to add them.',
  'co.saving': 'Saving…',
  'co.complete': 'Complete sale · {total}',
  'co.completed': 'Sale completed',
  'co.print': 'Print receipt',
  'co.newSale': 'New sale',
  'co.onlyInStock': 'Only {n} "{name}" in stock',
  'co.discountRange': 'Discount must be between 0 and the subtotal',
  'co.less': 'Less',
  'co.more': 'More',
  'pay.cash': 'Cash',
  'pay.card': 'Card',
  'pay.other': 'Other',
  'receipt.number': 'Receipt #{n}',
  'receipt.thanks': 'Thank you!',

  // stylists
  'sty.day': "Stylists' day",
  'sty.clients': 'clients',
  'sty.done': 'done',
  'sty.waiting': 'waiting',
  'sty.noUpcoming': 'No upcoming reservations',
  'sty.none': 'No stylists yet.',
  'sty.commission': 'Commission % (on services)',

  // services / products
  'svc.service': 'Service',
  'svc.price': 'Price',
  'svc.minutes': 'Minutes',
  'prod.product': 'Product',
  'prod.sellPrice': 'Sell price',
  'prod.cost': 'Cost',
  'prod.inStock': 'In stock',
  'prod.lowStockAt': 'Low-stock alert at',

  // reports
  'rep.thisMonth': 'This month',
  'rep.from': 'From',
  'rep.income': 'Income',
  'rep.sales': 'Sales',
  'rep.discountsGiven': 'Discounts given',
  'rep.paidBy': 'Paid by {method}',
  'rep.clients': 'Clients',
  'rep.commission': 'Commission',
  'rep.whatSold': 'What sold',
  'rep.item': 'Item',
  'rep.type': 'Type',
  'rep.qty': 'Qty',
  'rep.incomeByDay': 'Income by day',
  'rep.lowStock': 'Low stock',
  'rep.alertAt': 'Alert at',
  'rep.when': 'When',
  'rep.items': 'Items',
  'rep.paid': 'Paid',
  'rep.nothing': 'Nothing in this period.',
  'rep.noStylist': 'No stylist',
  'kind.service': 'Service',
  'kind.product': 'Product',

  // users
  'usr.add': '+ Add user',
  'usr.addTitle': 'Add user',
  'usr.editTitle': 'Edit user',
  'usr.note': 'Owners see everything. Staff can take reservations and payments, but cannot see reports or change prices.',
  'usr.role': 'Role',
  'usr.newPassword': 'New password (leave empty to keep the current one)',
  'usr.activeCanLogin': 'Active (can log in)',
  'role.owner': 'Owner',
  'role.staff': 'Staff',
}

type Key = keyof typeof en

const ar: Record<Key, string> = {
  save: 'حفظ',
  cancel: 'إلغاء',
  close: 'إغلاق',
  edit: 'تعديل',
  add: '+ إضافة',
  addTitle: 'إضافة',
  editTitle: 'تعديل',
  search: 'بحث…',
  noMatches: 'لا توجد نتائج',
  yes: 'نعم',
  no: 'لا',
  loading: 'جارٍ التحميل…',
  walkIn: 'بدون موعد',
  logout: 'تسجيل الخروج',
  today: 'اليوم',
  nothingYet: 'لا توجد بيانات بعد.',
  date: 'التاريخ',
  to: 'إلى',
  dismiss: 'إخفاء',
  prevDay: 'اليوم السابق',
  nextDay: 'اليوم التالي',
  name: 'الاسم',
  phone: 'الهاتف',
  notes: 'ملاحظات',
  active: 'مفعّل',
  client: 'الزبون',
  stylist: 'الحلاق',
  subtotal: 'المجموع الفرعي',
  discount: 'الخصم',
  total: 'الإجمالي',
  networkError: 'تعذّر الاتصال بالخادم. تحقّق من الاتصال وحاول مرة أخرى.',
  requestFailed: 'فشل الطلب ({status})',

  'tab.reservations': 'الحجوزات',
  'tab.checkout': 'الدفع',
  'tab.stylists': 'الحلاقون',
  'tab.clients': 'الزبائن',
  'tab.services': 'الخدمات',
  'tab.products': 'المنتجات',
  'tab.reports': 'التقارير',
  'tab.users': 'المستخدمون',

  'auth.firstTime': 'أول استخدام: أنشئ حساب المالك.',
  'auth.loginToContinue': 'سجّل الدخول للمتابعة.',
  'auth.yourName': 'اسمك',
  'auth.username': 'اسم المستخدم',
  'auth.password': 'كلمة المرور',
  'auth.password8': 'كلمة المرور (8 أحرف على الأقل)',
  'auth.createAccount': 'إنشاء الحساب',
  'auth.login': 'تسجيل الدخول',

  'res.allStylists': 'كل الحلاقين',
  'res.new': '+ حجز جديد',
  'res.newTitle': 'حجز جديد',
  'res.editTitle': 'تعديل الحجز',
  'res.addStylistFirst': 'أضف حلاقاً أولاً (من تبويب الحلاقون) لتبدأ باستقبال الحجوزات.',
  'res.time': 'الوقت',
  'res.status': 'الحالة',
  'res.none': 'لا توجد حجوزات في هذا اليوم.',
  'res.minutes': '{n} دقيقة',
  'res.checkout': 'الدفع',
  'res.noShow': 'لم يحضر',
  'res.cancel': 'إلغاء الحجز',
  'res.walkInNoRecord': 'بدون موعد (بدون سجل زبون)',
  'res.newClient': '+ زبون جديد',
  'res.newClientName': 'اسم الزبون الجديد',
  'res.pickExisting': 'اختيار زبون مسجّل',
  'res.noServices': 'لا توجد خدمات بعد (تبويب الخدمات).',
  'res.confirmCancel': 'هل تريد إلغاء هذا الحجز؟',
  'res.confirmNoShow': 'هل تريد تسجيل أن الزبون لم يحضر؟',
  'res.filterByStylist': 'تصفية حسب الحلاق',
  'status.booked': 'محجوز',
  'status.done': 'منتهٍ',
  'status.cancelled': 'ملغى',
  'status.no_show': 'لم يحضر',

  'co.fromReservation': 'من حجز',
  'co.noServices': 'لا توجد خدمات بعد.',
  'co.noProducts': 'لا توجد منتجات بعد.',
  'co.inStock': '{n} في المخزون',
  'co.bill': 'الفاتورة',
  'co.noStylist': 'بدون حلاق (منتجات فقط)',
  'co.tapToAdd': 'اضغط على الخدمات والمنتجات لإضافتها.',
  'co.saving': 'جارٍ الحفظ…',
  'co.complete': 'إتمام البيع · {total}',
  'co.completed': 'تم البيع',
  'co.print': 'طباعة الإيصال',
  'co.newSale': 'بيع جديد',
  'co.onlyInStock': 'المتوفر من "{name}" في المخزون {n} فقط',
  'co.discountRange': 'يجب أن يكون الخصم بين 0 والمجموع الفرعي',
  'co.less': 'أقل',
  'co.more': 'أكثر',
  'pay.cash': 'نقداً',
  'pay.card': 'بطاقة',
  'pay.other': 'أخرى',
  'receipt.number': 'إيصال رقم {n}',
  'receipt.thanks': 'شكراً لكم!',

  'sty.day': 'يوم الحلاقين',
  'sty.clients': 'زبائن',
  'sty.done': 'منتهٍ',
  'sty.waiting': 'بالانتظار',
  'sty.noUpcoming': 'لا توجد حجوزات قادمة',
  'sty.none': 'لا يوجد حلاقون بعد.',
  'sty.commission': 'نسبة العمولة % (على الخدمات)',

  'svc.service': 'الخدمة',
  'svc.price': 'السعر',
  'svc.minutes': 'الدقائق',
  'prod.product': 'المنتج',
  'prod.sellPrice': 'سعر البيع',
  'prod.cost': 'الكلفة',
  'prod.inStock': 'في المخزون',
  'prod.lowStockAt': 'تنبيه نقص المخزون عند',

  'rep.thisMonth': 'هذا الشهر',
  'rep.from': 'من',
  'rep.income': 'الدخل',
  'rep.sales': 'المبيعات',
  'rep.discountsGiven': 'الخصومات الممنوحة',
  'rep.paidBy': 'المدفوع: {method}',
  'rep.clients': 'الزبائن',
  'rep.commission': 'العمولة',
  'rep.whatSold': 'ما تم بيعه',
  'rep.item': 'الصنف',
  'rep.type': 'النوع',
  'rep.qty': 'الكمية',
  'rep.incomeByDay': 'الدخل حسب اليوم',
  'rep.lowStock': 'مخزون منخفض',
  'rep.alertAt': 'التنبيه عند',
  'rep.when': 'الوقت',
  'rep.items': 'الأصناف',
  'rep.paid': 'طريقة الدفع',
  'rep.nothing': 'لا توجد بيانات في هذه الفترة.',
  'rep.noStylist': 'بدون حلاق',
  'kind.service': 'خدمة',
  'kind.product': 'منتج',

  'usr.add': '+ إضافة مستخدم',
  'usr.addTitle': 'إضافة مستخدم',
  'usr.editTitle': 'تعديل المستخدم',
  'usr.note': 'المالك يرى كل شيء. الموظف يستطيع تسجيل الحجوزات والمدفوعات، لكنه لا يرى التقارير ولا يغيّر الأسعار.',
  'usr.role': 'الدور',
  'usr.newPassword': 'كلمة مرور جديدة (اتركها فارغة للإبقاء على الحالية)',
  'usr.activeCanLogin': 'مفعّل (يستطيع تسجيل الدخول)',
  'role.owner': 'مالك',
  'role.staff': 'موظف',
}

const dictionaries: Record<Lang, Record<Key, string>> = { en, ar }
const STORAGE_KEY = 'salon_lang'

let current: Lang = localStorage.getItem(STORAGE_KEY) === 'ar' ? 'ar' : 'en'
const listeners = new Set<() => void>()

function applyToDocument() {
  document.documentElement.lang = current
  document.documentElement.dir = current === 'ar' ? 'rtl' : 'ltr'
}
applyToDocument()

export const getLang = () => current

export function setLang(lang: Lang) {
  current = lang
  localStorage.setItem(STORAGE_KEY, lang)
  applyToDocument()
  listeners.forEach((notify) => notify())
}

// Re-renders the calling component when the language changes.
export function useLang(): Lang {
  return useSyncExternalStore((notify) => {
    listeners.add(notify)
    return () => listeners.delete(notify)
  }, getLang)
}

// Text for the current language. {placeholders} are filled from `params`.
// An unknown key is returned unchanged, so plain text can be passed through too.
export function t(key: Key | (string & {}), params?: Record<string, string | number>): string {
  let text = dictionaries[current][key as Key] ?? en[key as Key] ?? key
  if (params) for (const [name, value] of Object.entries(params)) text = text.replaceAll(`{${name}}`, String(value))
  return text
}
