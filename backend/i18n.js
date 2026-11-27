// Arabic versions of the error messages the API returns.
// The frontend sends the header "X-Lang: ar" and the error handler calls translateError().
// A message with no translation here is returned in English.

const FIELD_NAMES = {
  name: 'الاسم',
  phone: 'الهاتف',
  notes: 'الملاحظات',
  price: 'السعر',
  cost: 'الكلفة',
  stock: 'المخزون',
  low_stock_at: 'حد تنبيه المخزون',
  duration_min: 'الدقائق',
  commission_pct: 'نسبة العمولة',
  username: 'اسم المستخدم',
  discount: 'الخصم',
  quantity: 'الكمية',
  date: 'التاريخ',
  time: 'الوقت',
  'from date': 'تاريخ البداية',
  'to date': 'تاريخ النهاية',
  stylist: 'الحلاق',
  client: 'الزبون',
  service: 'الخدمة',
  reservation: 'الحجز',
  item: 'الصنف',
  id: 'المعرّف',
}
const field = (name) => FIELD_NAMES[name.toLowerCase()] || name

const EXACT = {
  'Username must be 3+ letters, numbers, dots or dashes': 'اسم المستخدم يجب أن يكون 3 خانات على الأقل من أحرف إنجليزية أو أرقام أو نقاط أو شرطات',
  'Password must be at least 8 characters': 'كلمة المرور يجب ألا تقل عن 8 أحرف',
  'Only the owner can do this': 'هذه العملية متاحة للمالك فقط',
  'Setup is already done': 'تم إعداد النظام مسبقاً',
  'Too many wrong attempts. Try again in 15 minutes.': 'محاولات خاطئة كثيرة. حاول مرة أخرى بعد 15 دقيقة.',
  'Wrong username or password': 'اسم المستخدم أو كلمة المرور غير صحيحة',
  'Please log in': 'الرجاء تسجيل الدخول',
  'Not found': 'غير موجود',
  'Too many services': 'عدد الخدمات كبير جداً',
  'Stylist not found': 'الحلاق غير موجود',
  'Client not found': 'الزبون غير موجود',
  'Service not found': 'الخدمة غير موجودة',
  'Reservation not found': 'الحجز غير موجود',
  'Only booked reservations can be edited': 'يمكن تعديل الحجوزات القائمة فقط',
  'Only booked reservations can be changed': 'يمكن تغيير الحجوزات القائمة فقط',
  'Invalid status': 'حالة غير صالحة',
  'Add at least one service or product': 'أضف خدمة أو منتجاً واحداً على الأقل',
  'Invalid item': 'صنف غير صالح',
  'Quantity must be at least 1': 'الكمية يجب ألا تقل عن 1',
  'An item in the bill no longer exists': 'أحد أصناف الفاتورة لم يعد موجوداً',
  'Choose the stylist who did the service': 'اختر الحلاق الذي قدّم الخدمة',
  'This reservation was already closed': 'هذا الحجز مغلق مسبقاً',
  'Choose a payment method': 'اختر طريقة الدفع',
  'Discount cannot be more than the total': 'لا يمكن أن يزيد الخصم على الإجمالي',
  'That username is already taken': 'اسم المستخدم مستخدَم مسبقاً',
  'You cannot disable or demote your own account': 'لا يمكنك تعطيل حسابك أو تغيير دوره',
  'User not found': 'المستخدم غير موجود',
  'Something went wrong on the server': 'حدث خطأ في الخادم',
}

const PATTERNS = [
  [/^This stylist already has a reservation at (\d\d:\d\d)$/, (m) => `لدى هذا الحلاق حجز آخر عند الساعة ${m[1]}`],
  [/^Not enough "(.*)" in stock$/, (m) => `الكمية المتوفرة من "${m[1]}" في المخزون غير كافية`],
  [/^(.+) must be a whole number between 0 and (\d+)$/, (m) => `${field(m[1])}: يجب أن يكون رقماً صحيحاً بين 0 و ${m[2]}`],
  [/^(.+) is required$/, (m) => `${field(m[1])}: حقل مطلوب`],
  [/^(.+) is too long$/, (m) => `${field(m[1])}: النص طويل جداً`],
  [/^Invalid (.+)$/, (m) => `${field(m[1])}: قيمة غير صالحة`],
]

export function translateError(message, lang) {
  if (lang !== 'ar') return message
  if (EXACT[message]) return EXACT[message]
  for (const [regex, build] of PATTERNS) {
    const match = message.match(regex)
    if (match) return build(match)
  }
  return message
}
