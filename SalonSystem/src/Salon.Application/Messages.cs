namespace Salon.Application;

/// <summary>Every error message of the system, in English and Arabic.</summary>
public static class Messages
{
    private static readonly Dictionary<string, (string En, string Ar)> Texts = new()
    {
        ["Required"] = ("{0} is required", "{0}: حقل مطلوب"),
        ["TooLong"] = ("{0} is too long", "{0}: النص طويل جداً"),
        ["OutOfRange"] = ("{0} must be between {1} and {2}", "{0}: يجب أن يكون بين {1} و {2}"),
        ["UsernameFormat"] = ("Username must be 3+ letters, numbers, dots or dashes", "اسم المستخدم يجب أن يكون 3 خانات على الأقل من أحرف إنجليزية أو أرقام أو نقاط أو شرطات"),
        ["PasswordLength"] = ("Password must be at least 8 characters", "كلمة المرور يجب ألا تقل عن 8 أحرف"),
        ["AdminOnly"] = ("Only the admin can do this", "هذه العملية متاحة للمدير فقط"),
        ["SetupDone"] = ("Setup is already done", "تم إعداد النظام مسبقاً"),
        ["TooManyAttempts"] = ("Too many wrong attempts. Try again in 15 minutes.", "محاولات خاطئة كثيرة. حاول مرة أخرى بعد 15 دقيقة."),
        ["WrongLogin"] = ("Wrong username or password", "اسم المستخدم أو كلمة المرور غير صحيحة"),
        ["PleaseLogin"] = ("Please log in", "الرجاء تسجيل الدخول"),
        ["NotFound"] = ("Not found", "غير موجود"),
        ["TooManyServices"] = ("Too many services", "عدد الخدمات كبير جداً"),
        ["StylistNotFound"] = ("Stylist not found", "الحلاق غير موجود"),
        ["ClientNotFound"] = ("Client not found", "الزبون غير موجود"),
        ["ServiceNotFound"] = ("Service not found", "الخدمة غير موجودة"),
        ["ReservationNotFound"] = ("Reservation not found", "الحجز غير موجود"),
        ["OnlyBookedEdit"] = ("Only booked reservations can be edited", "يمكن تعديل الحجوزات القائمة فقط"),
        ["OnlyBookedChange"] = ("Only booked reservations can be changed", "يمكن تغيير الحجوزات القائمة فقط"),
        ["InvalidStatus"] = ("Invalid status", "حالة غير صالحة"),
        ["StylistBusy"] = ("This stylist already has a reservation at {0}", "لدى هذا الحلاق حجز آخر عند الساعة {0}"),
        ["EmptyBill"] = ("Add at least one service or product", "أضف خدمة أو منتجاً واحداً على الأقل"),
        ["TooManyItems"] = ("Too many items in one bill", "عدد الأصناف في الفاتورة كبير جداً"),
        ["QuantityMin"] = ("Quantity must be between 1 and 1000", "الكمية يجب أن تكون بين 1 و 1000"),
        ["ItemGone"] = ("An item in the bill is no longer available", "أحد أصناف الفاتورة لم يعد متوفراً"),
        ["ChooseStylist"] = ("Choose the stylist who did the service", "اختر الحلاق الذي قدّم الخدمة"),
        ["ReservationClosed"] = ("This reservation was already closed", "هذا الحجز مغلق مسبقاً"),
        ["DiscountTooBig"] = ("Discount must be between 0 and the subtotal", "يجب أن يكون الخصم بين 0 والمجموع الفرعي"),
        ["NotEnoughStock"] = ("Not enough \"{0}\" in stock", "الكمية المتوفرة من \"{0}\" في المخزون غير كافية"),
        ["UsernameTaken"] = ("That username is already taken", "اسم المستخدم مستخدَم مسبقاً"),
        ["SelfDemote"] = ("You cannot disable or demote your own account", "لا يمكنك تعطيل حسابك أو تغيير دوره"),
        ["UserNotFound"] = ("User not found", "المستخدم غير موجود"),
        ["StaleData"] = ("This record was just changed by someone else. Reload and try again.", "تم تعديل هذا السجل للتو من مستخدم آخر. أعد التحميل وحاول مرة أخرى."),
        ["FeedbackNotFound"] = ("This message no longer exists", "هذه الرسالة لم تعد موجودة"),
        ["InvalidDate"] = ("Invalid date", "تاريخ غير صالح"),
        ["InvalidRequest"] = ("The request is not valid", "الطلب غير صالح"),
        ["ServerError"] = ("Something went wrong on the server", "حدث خطأ في الخادم"),
    };

    private static readonly Dictionary<string, (string En, string Ar)> Fields = new()
    {
        ["Name"] = ("Name", "الاسم"),
        ["Phone"] = ("Phone", "الهاتف"),
        ["Notes"] = ("Notes", "الملاحظات"),
        ["Price"] = ("Price", "السعر"),
        ["Cost"] = ("Cost", "الكلفة"),
        ["Stock"] = ("Stock", "المخزون"),
        ["LowStockAt"] = ("Low-stock alert", "حد تنبيه المخزون"),
        ["DurationMin"] = ("Minutes", "الدقائق"),
        ["CommissionPct"] = ("Commission %", "نسبة العمولة"),
        ["Username"] = ("Username", "اسم المستخدم"),
        ["Discount"] = ("Discount", "الخصم"),
    };

    public static string Format(string key, string language, params object[] args)
    {
        bool arabic = language.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
        if (!Texts.TryGetValue(key, out var text)) return key;
        object[] shown = args
            .Select(a => a is FieldName f ? (Fields.TryGetValue(f.Key, out var name) ? (arabic ? name.Ar : name.En) : f.Key) : a)
            .ToArray();
        return string.Format(arabic ? text.Ar : text.En, shown);
    }
}
