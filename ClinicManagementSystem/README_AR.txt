المرحلة الثالثة - فرض تغيير كلمة المرور للحسابات الجديدة

محتويات الحزمة:
- Models/ApplicationUser.cs
- ViewModels/AccountViewModels.cs
- Controllers/AccountController.cs
- Program.cs
- Data/DbInitializer.cs
- Views/Account/ChangePassword.cshtml
- Views/Account/CreateUser.cshtml
- Views/Account/Users.cshtml

مهم قبل التركيب:
1) خذ نسخة احتياطية من قاعدة ClinicManagementDb.
2) احتفظ بنسخة من ملفات المشروع الحالية.
3) استبدل الملفات بنفس المسارات الموجودة داخل المشروع.
4) لا تحذف مجلد Migrations ولا تعدل migration القديمة.

بعد تركيب الملفات:
1) افتح Package Manager Console واختر مشروع ClinicManagementSystem كـ Default project.
2) نفّذ:
   Add-Migration AddMustChangePassword
3) افتح ملف Migration الذي تم إنشاؤه وأرسل محتواه للمراجعة قبل تشغيل Update-Database.
4) لا تنفذ Update-Database قبل مراجعة migration.

المتوقع من Migration:
إضافة عمود MustChangePassword من نوع bit إلى AspNetUsers مع defaultValue: false.
هذا يحافظ على المستخدم الحالي ويجعل الحسابات الموجودة false.

بعد الموافقة على migration:
   Update-Database

ثم:
   dotnet build

اختبار السلوك:
- تسجيل الدخول بحساب الأدمن الحالي: يجب أن يعمل كالمعتاد دون إجبار على تغيير كلمة المرور.
- إنشاء مستخدم جديد من صفحة المستخدمين: يجب أن تظهر له رسالة تغيير كلمة المرور بعد تسجيل الدخول.
- محاولة فتح أي صفحة أخرى قبل تغيير كلمة المرور: يجب تحويله إلى صفحة تغيير كلمة المرور.
- بعد تغيير كلمة المرور: يجب أن يستطيع استخدام النظام.

ملاحظة:
بيئة إعداد الملفات هنا لا تحتوي على dotnet SDK، لذلك لم أتمكن من تنفيذ build أو توليد Migration آليًا. لهذا السبب لم أضمّن Migration يدوية أو أطلب تشغيل Update-Database قبل مراجعة الملف الذي سيولده EF Core على جهازك.
