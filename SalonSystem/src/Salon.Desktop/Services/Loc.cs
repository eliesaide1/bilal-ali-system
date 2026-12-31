using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;

namespace Salon.Desktop.Services;

/// <summary>
/// English and Arabic texts of the whole program.
/// In XAML: Text="{l:Tr save}". In code: Loc.T("save").
/// Switching the language updates every bound text and flips the layout to right-to-left.
/// </summary>
public class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Language { get; private set; } = "en";
    public bool IsArabic => Language == "ar";
    public FlowDirection Direction => IsArabic ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>The name of the language the switch button changes to.</summary>
    public string OtherLanguageName => IsArabic ? "English" : "العربية";

    public string this[string key] => Texts.TryGetValue(key, out var text) ? (IsArabic ? text.Ar : text.En) : key;

    public void SetLanguage(string language)
    {
        Language = language == "ar" ? "ar" : "en";
        AppConfig.SaveLanguage(Language);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty)); // empty = everything changed
    }

    public static string T(string key, params object[] args) => args.Length == 0 ? Instance[key] : string.Format(Instance[key], args);

    private static readonly Dictionary<string, (string En, string Ar)> Texts = new()
    {
        // common
        ["save"] = ("Save", "حفظ"),
        ["cancel"] = ("Cancel", "إلغاء"),
        ["close"] = ("Close", "إغلاق"),
        ["edit"] = ("Edit", "تعديل"),
        ["add"] = ("+ Add", "+ إضافة"),
        ["addTitle"] = ("Add", "إضافة"),
        ["editTitle"] = ("Edit", "تعديل"),
        ["search"] = ("Search…", "بحث…"),
        ["yes"] = ("Yes", "نعم"),
        ["no"] = ("No", "لا"),
        ["loading"] = ("Loading…", "جارٍ التحميل…"),
        ["walkIn"] = ("Walk-in", "بدون موعد"),
        ["logout"] = ("Log out", "تسجيل الخروج"),
        ["today"] = ("Today", "اليوم"),
        ["date"] = ("Date", "التاريخ"),
        ["name"] = ("Name", "الاسم"),
        ["phone"] = ("Phone", "الهاتف"),
        ["notes"] = ("Notes", "ملاحظات"),
        ["active"] = ("Active", "مفعّل"),
        ["client"] = ("Client", "الزبون"),
        ["stylist"] = ("Stylist", "الحلاق"),
        ["subtotal"] = ("Subtotal", "المجموع الفرعي"),
        ["discount"] = ("Discount", "الخصم"),
        ["total"] = ("Total", "الإجمالي"),
        ["refresh"] = ("Refresh", "تحديث"),
        ["retry"] = ("Try again", "إعادة المحاولة"),
        ["networkError"] = ("Cannot reach the server. Check the connection and try again.", "تعذّر الاتصال بالخادم. تحقّق من الاتصال وحاول مرة أخرى."),
        ["requestFailed"] = ("Request failed ({0})", "فشل الطلب ({0})"),
        ["sessionExpired"] = ("Your session has ended. Please log in again.", "انتهت الجلسة. الرجاء تسجيل الدخول من جديد."),
        ["invalidNumber"] = ("{0}: enter a valid number", "{0}: أدخل رقماً صالحاً"),
        ["requiredField"] = ("{0} is required", "{0}: حقل مطلوب"),
        ["saved"] = ("Saved", "تم الحفظ"),
        ["startingServer"] = ("Starting the system…", "جارٍ تشغيل النظام…"),
        ["serverDown"] = ("The system's server is not running and could not be started. Check that SQL Server is running, then try again.", "خادم النظام لا يعمل وتعذّر تشغيله. تأكد من أن SQL Server يعمل ثم حاول مرة أخرى."),

        // navigation
        ["nav_reservations"] = ("Reservations", "الحجوزات"),
        ["nav_checkout"] = ("Checkout", "الدفع"),
        ["nav_clients"] = ("Clients", "الزبائن"),
        ["nav_stylists"] = ("Stylists", "الحلاقون"),
        ["nav_services"] = ("Services", "الخدمات"),
        ["nav_products"] = ("Products", "المنتجات"),
        ["nav_reports"] = ("Reports", "التقارير"),
        ["nav_users"] = ("Users", "المستخدمون"),
        ["nav_logs"] = ("Activity log", "سجل النشاط"),
        ["nav_feedback"] = ("Feedback", "آراء الزبائن"),
        ["nav_manage"] = ("MANAGE", "الإدارة"),
        ["nav_daily"] = ("DAILY WORK", "العمل اليومي"),

        // login / setup
        ["auth_firstTime"] = ("First time here: create the admin account.", "أول استخدام: أنشئ حساب المدير."),
        ["auth_loginToContinue"] = ("Log in to continue.", "سجّل الدخول للمتابعة."),
        ["auth_yourName"] = ("Your name", "اسمك"),
        ["auth_username"] = ("Username", "اسم المستخدم"),
        ["auth_password"] = ("Password", "كلمة المرور"),
        ["auth_password8"] = ("Password (8+ characters)", "كلمة المرور (8 أحرف على الأقل)"),
        ["auth_createAccount"] = ("Create account", "إنشاء الحساب"),
        ["auth_login"] = ("Log in", "تسجيل الدخول"),

        // reservations
        ["res_allStylists"] = ("All stylists", "كل الحلاقين"),
        ["res_new"] = ("+ New reservation", "+ حجز جديد"),
        ["res_newTitle"] = ("New reservation", "حجز جديد"),
        ["res_editTitle"] = ("Edit reservation", "تعديل الحجز"),
        ["res_addStylistFirst"] = ("Add a stylist first (Stylists page) to start taking reservations.", "أضف حلاقاً أولاً (من صفحة الحلاقون) لتبدأ باستقبال الحجوزات."),
        ["res_time"] = ("Time", "الوقت"),
        ["res_timeHint"] = ("Time (HH:mm)", "الوقت (س:د)"),
        ["res_invalidTime"] = ("Enter the time as HH:mm, for example 14:30", "أدخل الوقت بصيغة س:د، مثلاً 14:30"),
        ["res_status"] = ("Status", "الحالة"),
        ["res_none"] = ("No reservations for this day.", "لا توجد حجوزات في هذا اليوم."),
        ["res_minutes"] = ("{0} min", "{0} دقيقة"),
        ["res_duration"] = ("Length", "المدة"),
        ["res_checkout"] = ("Checkout", "الدفع"),
        ["res_noShow"] = ("No-show", "لم يحضر"),
        ["res_cancel"] = ("Cancel", "إلغاء الحجز"),
        ["res_walkInNoRecord"] = ("Walk-in (no client record)", "بدون موعد (بدون سجل زبون)"),
        ["res_newClient"] = ("New client", "زبون جديد"),
        ["res_newClientName"] = ("New client name", "اسم الزبون الجديد"),
        ["res_noServices"] = ("No services yet (Services page).", "لا توجد خدمات بعد (صفحة الخدمات)."),
        ["res_confirmCancel"] = ("Cancel this reservation?", "هل تريد إلغاء هذا الحجز؟"),
        ["res_confirmNoShow"] = ("Mark as no-show?", "هل تريد تسجيل أن الزبون لم يحضر؟"),
        ["status_Booked"] = ("Booked", "محجوز"),
        ["status_Done"] = ("Done", "منتهٍ"),
        ["status_Cancelled"] = ("Cancelled", "ملغى"),
        ["status_NoShow"] = ("No-show", "لم يحضر"),

        // checkout
        ["co_fromReservation"] = ("From reservation", "من حجز"),
        ["co_noServices"] = ("No services yet.", "لا توجد خدمات بعد."),
        ["co_noProducts"] = ("No products yet.", "لا توجد منتجات بعد."),
        ["co_inStock"] = ("{0} in stock", "{0} في المخزون"),
        ["co_bill"] = ("Bill", "الفاتورة"),
        ["co_noStylist"] = ("None (products only)", "بدون حلاق (منتجات فقط)"),
        ["co_tapToAdd"] = ("Click services and products to add them.", "اضغط على الخدمات والمنتجات لإضافتها."),
        ["co_complete"] = ("Complete sale · {0}", "إتمام البيع · {0}"),
        ["co_completed"] = ("Sale completed", "تم البيع"),
        ["co_print"] = ("Print receipt", "طباعة الإيصال"),
        ["co_newSale"] = ("New sale", "بيع جديد"),
        ["co_onlyInStock"] = ("Only {0} \"{1}\" in stock", "المتوفر من \"{1}\" في المخزون {0} فقط"),
        ["co_discountRange"] = ("Discount must be between 0 and the subtotal", "يجب أن يكون الخصم بين 0 والمجموع الفرعي"),
        ["co_payment"] = ("Payment", "طريقة الدفع"),
        ["pay_Cash"] = ("Cash", "نقداً"),
        ["pay_Card"] = ("Card", "بطاقة"),
        ["pay_Other"] = ("Other", "أخرى"),
        ["receipt_number"] = ("Receipt #{0}", "إيصال رقم {0}"),
        ["receipt_thanks"] = ("Thank you!", "شكراً لكم!"),
        ["receipt_cashier"] = ("Cashier", "أمين الصندوق"),

        // stylists / services / products
        ["sty_commission"] = ("Commission % (on services)", "نسبة العمولة % (على الخدمات)"),
        ["svc_service"] = ("Service", "الخدمة"),
        ["svc_price"] = ("Price", "السعر"),
        ["svc_minutes"] = ("Minutes", "الدقائق"),
        ["prod_product"] = ("Product", "المنتج"),
        ["prod_sellPrice"] = ("Sell price", "سعر البيع"),
        ["prod_cost"] = ("Cost", "الكلفة"),
        ["prod_inStock"] = ("In stock", "في المخزون"),
        ["prod_lowStockAt"] = ("Low-stock alert at", "تنبيه نقص المخزون عند"),
        ["crud_empty"] = ("Nothing here yet.", "لا توجد بيانات بعد."),
        ["crud_readOnly"] = ("Only the admin can change this list.", "تعديل هذه القائمة متاح للمدير فقط."),

        // reports
        ["rep_daily"] = ("Daily", "يومي"),
        ["rep_monthly"] = ("Monthly", "شهري"),
        ["rep_income"] = ("Income", "الدخل"),
        ["rep_sales"] = ("Sales", "المبيعات"),
        ["rep_discountsGiven"] = ("Discounts given", "الخصومات الممنوحة"),
        ["rep_commissionDue"] = ("Commission due", "العمولات المستحقة"),
        ["rep_paidBy"] = ("Paid by {0}", "المدفوع: {0}"),
        ["rep_summary"] = ("Summary", "الملخّص"),
        ["rep_clients"] = ("Clients", "الزبائن"),
        ["rep_commission"] = ("Commission", "العمولة"),
        ["rep_whatSold"] = ("What sold", "ما تم بيعه"),
        ["rep_item"] = ("Item", "الصنف"),
        ["rep_type"] = ("Type", "النوع"),
        ["rep_qty"] = ("Qty", "الكمية"),
        ["rep_incomeByDay"] = ("Income by day", "الدخل حسب اليوم"),
        ["rep_lowStock"] = ("Low stock", "مخزون منخفض"),
        ["rep_alertAt"] = ("Alert at", "التنبيه عند"),
        ["rep_when"] = ("When", "الوقت"),
        ["rep_items"] = ("Items", "الأصناف"),
        ["rep_paid"] = ("Paid", "طريقة الدفع"),
        ["rep_noStylist"] = ("No stylist", "بدون حلاق"),
        ["rep_cashier"] = ("Cashier", "أمين الصندوق"),
        ["kind_Service"] = ("Service", "خدمة"),
        ["kind_Product"] = ("Product", "منتج"),

        // users
        ["usr_add"] = ("+ Add user", "+ إضافة مستخدم"),
        ["usr_addTitle"] = ("Add user", "إضافة مستخدم"),
        ["usr_editTitle"] = ("Edit user", "تعديل المستخدم"),
        ["usr_note"] = ("The admin sees everything. Staff work as cashiers: reservations, checkout and clients, but no money reports and no price changes.", "المدير يرى كل شيء. الموظف يعمل كأمين صندوق: الحجوزات والدفع والزبائن، دون التقارير المالية ودون تغيير الأسعار."),
        ["usr_role"] = ("Role", "الدور"),
        ["usr_newPassword"] = ("New password (empty = keep the current one)", "كلمة مرور جديدة (فارغة = الإبقاء على الحالية)"),
        ["usr_activeCanLogin"] = ("Active (can log in)", "مفعّل (يستطيع تسجيل الدخول)"),
        ["role_Admin"] = ("Admin", "مدير"),
        ["role_Staff"] = ("Staff (cashier)", "موظف (أمين صندوق)"),

        // feedback from the website
        ["fb_kind_Feedback"] = ("Feedback", "رأي"),
        ["fb_kind_Complaint"] = ("Complaint", "شكوى"),
        ["fb_received"] = ("Received", "وقت الاستلام"),
        ["fb_type"] = ("Type", "النوع"),
        ["fb_message"] = ("Message", "الرسالة"),
        ["fb_unreadOnly"] = ("Unread only", "غير المقروءة فقط"),
        ["fb_none"] = ("No messages yet.", "لا توجد رسائل بعد."),
        ["fb_select"] = ("Select a message to read it.", "اختر رسالة لقراءتها."),
        ["fb_copy"] = ("Copy number", "نسخ الرقم"),
        ["fb_copied"] = ("Copied {0}", "تم نسخ {0}"),
        ["fb_markUnread"] = ("Mark as unread", "تعليم كغير مقروءة"),
        ["fb_readBy"] = ("Read by {0} · {1}", "قرأها {0} · {1}"),
        ["fb_newFeedback"] = ("New feedback from {0}", "رأي جديد من {0}"),
        ["fb_newComplaint"] = ("New complaint from {0}", "شكوى جديدة من {0}"),
        ["fb_lastChecked"] = ("Connected to the website · last checked at {0}", "متصل بالموقع · آخر تحقق عند {0}"),
        ["fb_waiting"] = ("Connected to the website · first check in progress", "متصل بالموقع · جارٍ التحقق الأول"),
        ["fb_notConnected"] = ("Not connected to the website yet: set Feedback:Key in the API's appsettings.json.", "غير متصل بالموقع بعد: اضبط Feedback:Key في ملف appsettings.json الخاص بالـ API."),
        ["fb_error"] = ("Could not reach the website: {0}", "تعذّر الوصول إلى الموقع: {0}"),

        // logs
        ["log_requests"] = ("API calls", "طلبات النظام"),
        ["log_audit"] = ("Data changes", "تغييرات البيانات"),
        ["log_time"] = ("Time", "الوقت"),
        ["log_user"] = ("User", "المستخدم"),
        ["log_method"] = ("Method", "الطريقة"),
        ["log_path"] = ("Path", "المسار"),
        ["log_statusCode"] = ("Status", "الحالة"),
        ["log_ms"] = ("Time (ms)", "المدة (ملّي ثانية)"),
        ["log_action"] = ("Action", "العملية"),
        ["log_entity"] = ("Record", "السجل"),
        ["log_id"] = ("Id", "المعرّف"),
        ["log_requestBody"] = ("Request body", "محتوى الطلب"),
        ["log_responseBody"] = ("Response", "الاستجابة"),
        ["log_oldValues"] = ("Before", "قبل"),
        ["log_newValues"] = ("After", "بعد"),
        ["log_errorsOnly"] = ("Errors only", "الأخطاء فقط"),
        ["log_page"] = ("Page {0} of {1} · {2} rows", "صفحة {0} من {1} · {2} سجل"),
        ["log_prev"] = ("‹ Newer", "‹ الأحدث"),
        ["log_next"] = ("Older ›", "الأقدم ›"),
        ["log_selectRow"] = ("Select a row to see its details.", "اختر سجلاً لعرض تفاصيله."),
    };
}

/// <summary>XAML: Text="{l:Tr save}". The text follows the selected language.</summary>
[MarkupExtensionReturnType(typeof(object))]
public class TrExtension(string key) : MarkupExtension
{
    [ConstructorArgument("key")]
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding($"[{Key}]") { Source = Loc.Instance, Mode = BindingMode.OneWay }.ProvideValue(serviceProvider);
}
