# نظام إدارة جامعة العبور (OUST)

مشروع مادة Data Structures. نظام لإدارة شؤون الطلبة: دخول بأدوار مختلفة، مقررات وسكاشن وجداول، درجات وحضور، مصاريف وإنذارات، شات، ومستشار يساعد الطالب في شرح المواضيع واختيار المقررات.

## الموجود في المشروع

- واجهة عربية RTL بـ HTML و CSS و JavaScript، من غير أي build step.
- API بـ ASP.NET Core 8، والبيانات كلها في ملف Excel واحد.
- أربع كليات، وأربع فرق لكل كلية، 450 طالب في الفرقة.
- دخول بأربعة أدوار: إدارة، دكتور، معيد، طالب، وكل دور بيشوف اللي يخصه.
- درجات بمكوّنات لكل مقرر، وحضور، وجدول أسبوعي من غير تعارضات.
- مصاريف دراسية وإنذارات أكاديمية، مع إشعارات داخل النظام.
- شات لكل كلية وفرقة، ومستشار يشرح المصطلحات ويرشح مواد.

## التقنيات

الواجهة HTML و CSS و JavaScript. الخلفية ASP.NET Core 8 Web API. البيانات في ملف .xlsx. الشات بـ SignalR. المنشور على Railway، والواجهة على GitHub Pages.

## التشغيل محليًا

1. تحتاج .NET 8.
2. من مجلد `oust-university-system/backend` شغّل `dotnet run --project src/Oust.Api`.
3. افتح `oust-university-system/frontend/index.html` في المتصفح.
4. لو الـAPI مش شغال، الواجهة بتفتح لوحدها بوضع عرض ببيانات تجريبية.

## روابط

- النسخة الحية: [الموقع](https://xaster1.github.io/OUST-PROJECT/oust-university-system/frontend/index.html)
- المستودع: [XASTER1/OUST-PROJECT](https://github.com/XASTER1/OUST-PROJECT)

## الفريق

- ZYAD MOUSTAFA ABDALLA — 225470
- Abdelrahman Mahmoud Abdelgawad — 225253
- Abraam fady fathy — 225095
- Samir Saad Samir — 225077
- Amgad Adel — 225245
- Kerolos Melad Ishaq — 225442
- Yousef Naser Yousef — 225286
