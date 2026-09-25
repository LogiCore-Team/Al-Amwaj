 # محلات الأمواج | Al-Amwaj Marine & Fishing Equipment

<div align="center">

![Al-Amwaj Banner](wwwroot/images/logo/logo-header.png)

**منصة التجارة الإلكترونية لمعدات وأدوات الصيد البحري**  
*E-Commerce Platform for Marine & Fishing Gear — Powered by ASP.NET Core 9 & Tailwind CSS*

[![.NET 9.0](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![Tailwind CSS](https://img.shields.io/badge/Tailwind_CSS-3.4-38B2AC?logo=tailwind-css&logoColor=white)](https://tailwindcss.com/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-336791?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean_Architecture-brightgreen)](#-معمارية-المشروع--architecture)
[![RTL Ready](https://img.shields.io/badge/Language-Arabic_%28RTL%29-blue)](#-معايير-الواجهة-والتصميم)

</div>

---

## 📌 عن المشروع | About The Project

**محلات الأمواج** هو نظام تجارة إلكترونية متكامل مخصص لبيع وتسويق معدات الصيد والرياضات البحرية. يعتمد النظام على نموذج **طلب الكتالوج المباشر** (Catalog-Based Ordering) المربوط مباشرة عبر واتساب (WhatsApp Direct Checkout) بدون الحاجة إلى تسجيل حساب للمشتري، مع دعم التحديث اللحظي لأسعار العملات ومخزون المنتجات.

كما يتضمن النظام **لوحة إدارة متقدمة** لإدارة المنتجات، التصنيفات، العروض الترويجية، ومتابعة سجلات التدقيق (Audit Logs)، ويدعم الربط التفاعلي والتكامل المركزي عبر **Webhooks** مع منصات الإدارة الموحدة (LogiCore Control Panel).

---

## 🏗️ معمارية المشروع | Architecture

تم بناء المشروع باتباع مبادئ **Clean Architecture (Onion Architecture)** لضمان فصل الاهتمامات (Separation of Concerns) وسهولة الصيانة والاختبار:

```text
Al-Amwaj/
├── Core/                      # الطبقة المركزية (Entities, Domain Interfaces, Value Objects)
│   ├── Entities/              # كيانات النظام (Product, Category, Order, Promotion, ...)
│   └── Interfaces/            # واجهات المستودعات ومحركات الأعمال (Repositories Interfaces)
│
├── Application/               # طبقة حالات الاستخدام والتطبيقات (Use Cases & Business Logic)
│   ├── Common/                # النماذج المشتركة، التجريدات، ومعالجة العمليات
│   ├── DTOs/                  # كائنات نقل البيانات (Data Transfer Objects)
│   ├── Interfaces/            # واجهات الخدمات والتطبيقات الخارجية
│   └── Services/              # منطق الأعمال (Catalog, Cart, Inventory, Security)
│
├── Infrastructure/            # طبقة البنية التحتية والبيانات والاتصالات
│   ├── Persistence/           # قواعد البيانات، EF Core DbContext، التهيئات والتطبيقات
│   ├── Repositories/          # التطبيق الفعلي للمستودعات
│   └── External/              # الخدمات الخارجية (Email, Storage, Webhooks)
│
├── Presentation/              # طبقة العرض والتحكم (Controllers, ViewModels, Filters)
│   ├── Controllers/           # وحدات التحكم للمتجر وواجهات API
│   ├── Areas/Admin/           # وحدات التحكم الخاصة بلوحة الإدارة
│   ├── Filters/               # فلاتر الصلاحيات، حالات المتجر، والمزامنة
│   └── ViewModels/            # نماذج العرض الخاصة بالصفحات
│
├── Views/                     # قوالب Razor للواجهة العامة (Storefront Razor Views)
├── Areas/Admin/Views/         # قوالب Razor للوحة تحكم الإدارة (Admin Views)
│
├── wwwroot/                   # الملفات الثابتة المجمعة والجاهزة للإنتاج
│   ├── css/pages/             # ملفات CSS المستقلة لكل صفحة
│   ├── js/pages/              # ملفات JavaScript المستقلة لكل صفحة
│   └── images/                # وسائط وشعارات الموقع الثابتة
│
└── tests/                     # مشاريع الفحص والاختبارات الآلية (xUnit)
```

---

## 🚀 الميزات الرئيسية | Key Features

- **واجهة مستخدم عربية بالكامل (100% RTL):** متوافقة تماماً مع معايير الوصول (Accessibility) باستخدام خط `Cairo` وخصائص Tailwind المنطقية (`start`/`end`).
- **إتمام الطلبات عبر واتساب (WhatsApp Checkout):** توليد رسائل طلبات منسقة تلقائياً تشمل تفاصيل السلة، المنتجات، الكميات، والسعر الإجمالي.
- **تحديث العملات والأسعار التلقائي:** دعم تعدد العملات مع إمكانية التبديل اللحظي ومزامنة الأسعار مع لوحة التحكم.
- **لوحة إدارة شاملة (Admin Dashboard):**
  - إدارة المنتجات (الصور، المخزون، الأسعار، المواصفات).
  - إدارة التصنيفات والعروض الترويجية.
  - سجل تدقيق تفصيلي (Audit Log) لرصد كافة العمليات الحساسة.
  - إمكانية الإغلاق المؤقت أو وضع الصيانة مع استثناء حسابات الإدارة والمطورين.
- **مزامنة مركزية عبر الويب هوك (Webhook Synchronization):** استقبال إشارات التحديث الفوري للحالات والميزات من منصة الإدارة المركزية وتأمينها بتوقيعات `HMAC-SHA256`.
- **أمان عالي (Security & Rate Limiting):**
  - حماية كاملة ضد هجمات CSRF / XSS / SQL Injection.
  - حدود للطلبات (Rate Limiting) لمنع الإغراق.
  - عزل كامل للأسرار والمتغيرات البيئية الحساسة.

---

## 🛠️ التقنيات المستخدمة | Tech Stack

| المجال | التقنية |
| :--- | :--- |
| **لغة البرمجة وإطار العمل** | C# (.NET 9.0) / ASP.NET Core MVC |
| **قاعدة البيانات** | PostgreSQL 16+ عبر Entity Framework Core |
| **تصميم الواجهات** | Tailwind CSS 3.4 (معالجة عبر PostCSS) |
| **البرمجة التفاعلية بالواجهة** | Vanilla JavaScript (بدون مكاتب إضافية لضمان الأداء) |
| **الخط المعتمد** | Cairo Font |
| **محرك القوالب** | Razor Pages / Razor Views (.cshtml) |
| **الاختبارات** | xUnit, FluentAssertions, Moq |

---

## 💻 متطلبات التشغيل والتطوير المحلي | Local Setup Guide

### المتطلبات المسبقة (Prerequisites)
- تثبيت [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- تثبيت [Node.js (الإصدار 18 أو أحدث)](https://nodejs.org/)
- خادم [PostgreSQL](https://www.postgresql.org/) محلي أو سحابي

---

### خطوات التثبيت والتشغيل (Step-by-Step Installation)

#### 1. استنساخ المشروع (Clone Repository)
```bash
git clone https://github.com/LogiCore-Team/Al-Amwaj.git
cd Al-Amwaj
```

#### 2. إعداد المتغيرات البيئية (Environment Configuration)
قم بنسخ ملف المتغيرات النموذجية وإنشاء ملف `.env` الخاص بك محلياً:
```bash
# على أنظمة Windows (PowerShell)
Copy-Item .env.example .env

# على أنظمة Linux / macOS
cp .env.example .env
```

> **تنبيه أمني هام:**  
> ملف `.env` مضاف تلقائياً إلى `.gitignore` ويُحظر تماماً رفعه إلى GitHub.  
> قم بتعبئة بيانات الاتصال الخاصة بقاعدة بياناتك المحلية (Host, Port, User, Password) ومفاتيح الجلسات داخل ملف `.env`.

#### 3. تثبيت حزم الواجهة وتجميع الـ CSS
```bash
npm install
npm run build:css
```

> لمتابعة التعديلات على كلاسات Tailwind تلقائياً أثناء التطوير:
> ```bash
> npm run watch:css
> ```

#### 4. استعادة حزم المشروع وبناء الكود
```bash
dotnet restore
dotnet build
```

#### 5. تطبيق ترحيل قاعدة البيانات (Database Migrations)
```bash
dotnet ef database update
```

#### 6. تشغيل المشروع (Run Application)
```bash
dotnet run
```
افتح المتصفح وتوجه إلى الرابط الموضح في شاشة الأوامر (عادةً: `https://localhost:5001` أو `http://localhost:5000`).

---

## 🧪 تشغيل الفحوصات الآلية | Running Automated Tests

يحتوي المشروع على مجموعة فحوصات تغطي طبقات التطبيق المختلفة والتكامل مع قواعد البيانات:
```bash
dotnet test --logger "console;verbosity=normal"
```

---

## 📋 ميثاق التطوير وقواعد الكود | Development Guidelines

يلتزم فريق التطوير في **محلات الأمواج** بمجموعة من القواعد الصارمة الموضحة في وثيقة `AGENTS.md` و `DESIGN-SYSTEM.md`:

1. **مبدأ الفصل الكامل (Separation of Concerns):**
   - يمنع منعاً باتاً كتابة كود CSS داخل وسوم `<style>` أو JavaScript داخل وسوم `<script>` ضمن ملفات `.cshtml`.
   - كل صفحة تمتلك ملف تصميم مخصص `wwwroot/css/pages/{page}.css` وملف برمجة مخصص `wwwroot/js/pages/{page}.js`.
2. **مبدأ البساطة والاعتمادية (The Ponytail Principle):**
   - الاعتماد على إمكانيات HTML5 و CSS3 و Vanilla JS القياسية قبل التفكير في إضافة أي مكتبة طرف ثالث (Third-party library).
3. **التصميم العربي والاتجاه (RTL Standards):**
   - استخدام الخصائص المنطقية في Tailwind (`ps-`, `pe-`, `ms-`, `me-`, `text-start`, `text-end`).
   - اعتماد خط `Cairo` حصرياً لكافة عناصر النظام للحفاظ على سرعة التحميل وتناسق الهوية.

---

## 🔒 الأمان وإدارة الأسرار | Security & Secrets Management

- **انعدام الأسرار في المستودع (Zero Secret Commitment):** لا يتم تضمين أي كلمات مرور، سلاسل اتصال بقواعد البيانات، أو مفاتيح تشفير داخل الكود البرمجي إطلاقاً.
- في بيئة الإنتاج السحابية (Production / Render)، يتم تمرير كافة الإعدادات الحساسة عبر **Environment Variables** في لوحة استضافة المنصة.
- أي ثغرة أو ملاحظة أمنية يتم إبلاغ الفريق المسؤول عنها مباشرة عبر القنوات المعتمدة.

---

## 👥 الفريق والإشراف | Team & Maintenance

- **المشروع:** محلات الأمواج (Al-Amwaj)
- **الإشراف الفني:** LogiCore Team
- **الترخيص:** جميع الحقوق محفوظة © محلات الأمواج
