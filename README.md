# FastTodo — نسخة الصيانة (SE341)

نظام ويب لإدارة المهام: ASP.NET Core 8 MVC + Entity Framework Core 8 + SQL Server.
المصدر الأصلي: https://github.com/shadaAlarofi/FastTodo

## التشغيل

المتطلبات: .NET SDK 8، وSQL Server أو LocalDB (يأتي مع Visual Studio).

1. اضبط الاتصال في `appsettings.json`. القيمة الحالية لـ LocalDB. البدائل:
   - SQL Server محلي: `Server=.;Database=FastTodoDb;...`
   - SQL Express: `Server=.\\SQLEXPRESS;Database=FastTodoDb;...`
2. حدّد كلمة مرور المدير (لا تُحفظ في الكود):

   ```
   dotnet user-secrets set "SeedAdmin:Password" "اكتب-كلمة-قوية"
   ```

3. شغّل المشروع:

   ```
   dotnet run --launch-profile http
   ```

   تُنشأ قاعدة البيانات تلقائيًا في بيئة التطوير. افتح http://localhost:5053 وادخل بالبريد `admin@fasttodo.local`.

في Visual Studio: زر الفأرة الأيمن على المشروع ثم Manage User Secrets، واكتب:

```json
{ "SeedAdmin": { "Password": "اكتب-كلمة-قوية" } }
```

ثم اختر `http` من القائمة بجانب زر التشغيل الأخضر. خيار `https` يحتاج إلى الوثوق بشهادة التطوير المحلية (`dotnet dev-certs https --trust`)، وبدونها يظهر تحذير أمان بدل الصفحة.

قد يتأخر LocalDB في أول تشغيل فتظهر رسالة `Unable to connect to web server`. انتظر سطر `Application started` في نافذة الطرفية، ثم افتح http://localhost:5053.

## الترقية من النسخة الأصلية

اجعل اسم قاعدة البيانات في `appsettings.json` هو اسم قاعدتك الحالية، وخذ نسخة احتياطية، ثم شغّل `Update-Database` من Package Manager Console (أو `dotnet ef database update`)، أو نفّذ الملف `Database/SE341_Maintenance.sql`.

- الحسابات القديمة تدخل بكلمات مرورها نفسها، وتُرقّى تجزئتها عند أول دخول.
- حسابا المدير المنشوران على GitHub يُقفلان، ويُنشأ مدير جديد من `SeedAdmin`.
- إن وُجد بريد مكرر تتوقف الترقية ولا يتغير شيء. احذف التكرار ثم أعد المحاولة.

## الاختبار

على قاعدة بيانات تجريبية فقط، والتطبيق يعمل:

```
python tests/maintenance_tests.py --url http://localhost:5053 --admin-email admin@fasttodo.local --admin-password "كلمة مرور المدير"
```

ثلاث حالات (S08 وS11 وF13) تقرأ قاعدة SQLite مباشرة، فتظهر SKIP مع SQL Server.
