# محلات الأمواج | Al-Amwaj Storefront 🌊

<div align="center">

![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Neon-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Ready-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![Render](https://img.shields.io/badge/Deploy-Render-46E3B7?style=for-the-badge&logo=render&logoColor=black)
![Clean Architecture](https://img.shields.io/badge/Clean-Architecture-blue?style=for-the-badge)
![RTL Ready](https://img.shields.io/badge/Language-Arabic_%28RTL%29-10B981?style=for-the-badge)

**المنصة الإلكترونية المتطورة لمعدات وأدوات الصيد والرياضات البحرية — بتصميم نظيف وسرعة فائقة وتكامل مركزي فوري.**

📦 **المستودع المصدري (GitHub):** [LogiCore-Team / Al-Amwaj](https://github.com/LogiCore-Team/Al-Amwaj)

</div>

---

## 📌 نظرة عامة (Project Overview)

**متجر محلات الأمواج (Al-Amwaj Storefront - Site #3)** هو واجهة تجارة إلكترونية تفاعلية مبنية بتقنيات **ASP.NET Core (.NET 9)** وتنسيقات **Tailwind CSS** بنمط الاتجاه العربي الكامل (**100% RTL**).

يعتمد المتجر على نموذج تجاري موجه لخدمة الصيادين وهواة الرياضات البحرية:
- **الطلب المباشر عبر واتساب (WhatsApp Direct Checkout):** تجربة شراء سلسة بدون الحاجة لإنشاء حسابات مسبقة للعملاء، مع توليد رسائل طلب فورية منسقة بدقة.
- **التكامل المركزي مع لوحة التحكم (ControlPanel Integration):** ربط ثنائي مشفر مع منصة الإدارة المركزية (`MultiSiteManager`) عبر قنوات الـ Webhooks الفورية (`HMAC-SHA256`) وعمليات سحب اللقطات والتسوية الدورية (`Scheduled Snapshot Reconciliation`).
- **محرك القدرات وانحدار الصلاحيات (Fail-Closed Capabilities):** تفعيل وتحديد الميزات والموديولات التجارية المسموح بها للمتجر (`M01_CATALOG`، `M02_CART`، `M03_CHECKOUT`، `M05_OFFERS`، وغيرها) مع انحدار تلقائي لحجب الميزات التجارية عند انتهاء الاشتراك.
- **لوحة إدارة حصرية للمتجر (Store Admin Panel):** واجهة تشغيلية لإدارة كتالوج المنتجات، التصنيفات، العروض الترويجية، ومتابعة سجلات التدقيق والمبيعات السريعة.

---

## 📚 فهرس الوثائق الفنية والهندسية (Documentation Index)

| الوثيقة | الوصف الهندسي | الرابط المباشر |
| :--- | :--- | :--- |
| 🏗️ **المعمارية الهندسية** | هيكل الطبقات النظيفة، قواعد التبعية، سياسات Fail-Closed، وعزل الكيانات | [docs/architecture.md](docs/architecture.md) |
| 🔌 **دليل التكامل ونقاط الاتصال** | مواصفات واجهات Webhooks الواردة، توقيعات HMAC-SHA256، وسحب لقطات الحالة | [docs/api-integration.md](docs/api-integration.md) |
| 🚀 **دليل التشغيل والنشر السحابي** | خطوات بناء حاوية Docker، تكوين Render PaaS، وجدول متغيرات البيئة | [docs/deployment.md](docs/deployment.md) |

---

## 🏗️ المعمارية الهندسية (Clean Layered Architecture)

تم تنظيم المشروع داخل حل برمجي نظيف وموحد وفق مبادئ هندسة البرمجيات النظيفة وفصل الاهتمامات:

```mermaid
graph TD
    subgraph Presentation ["1. طبقة العرض والواجهات (Presentation Layer)"]
        MVC["Storefront MVC Controllers"]
        AdminMVC["Admin Controllers (/Areas/Admin)"]
        API["Integration Webhook Endpoints"]
        VM["ViewModels & Filters"]
    end

    subgraph Application ["2. طبقة التطبيق وحالات الاستخدام (Application Layer)"]
        Services["Business Services (Cart, Order, Promotions)"]
        Cache["Storefront Cache & Query Services"]
        DTOs["Application Models & DTOs"]
    end

    subgraph Core ["3. طبقة النطاق وقواعد الأعمال (Core Domain Layer)"]
        Entities["Domain Entities (Product, Category, Order)"]
        Interfaces["Domain Contracts & Interfaces"]
        CapDefs["Capability Engine Constants & Rules"]
    end

    subgraph Infrastructure ["4. طبقة البنية التحتية والبيانات (Infrastructure Layer)"]
        DB["PostgreSQL DbContexts (NeondbContext, UsersDbContext)"]
        Workers["Background Workers (Reconciliation, Visit Logging)"]
        Integration["ControlPanel HMAC Signers & Snapshot Clients"]
        External["External Services (Storage, SMTP Email)"]
    end

    Presentation --> Application
    Presentation --> Core
    Application --> Core
    Application --> Infrastructure
    Infrastructure --> Core
```

---

## 📁 هيكل المستودع المعتمد (Repository Directory Tree)

```text
LogiCore-Team/Al-Amwaj (GitHub Root)
├── AlAmwaj/                                # The isolated .NET 9 Web Application project
│   ├── Application/                        # Application services, DTOs, promotions
│   ├── Areas/                              # Admin area views and controllers
│   ├── Core/                               # Domain entities, capabilities, interfaces
│   ├── Infrastructure/                     # Persistence, integration, webhooks
│   ├── Presentation/                       # MVC & API controllers, ViewModels, filters
│   ├── Views/                              # Storefront Razor views
│   ├── wwwroot/                            # Static assets (CSS, JS, images)
│   ├── App_Data/                           # Local app data & dynamic image storage
│   ├── Properties/                         # launchSettings.json
│   ├── AlAmwaj.csproj                      # Main project file
│   ├── Program.cs                          # Application entrypoint & DI setup
│   ├── GlobalUsings.cs                     # Centralized global usings
│   ├── appsettings.json                    # Base configuration
│   ├── appsettings.Development.json        # Sanitized development configuration
│   ├── package.json                        # Frontend dependencies
│   ├── package-lock.json                   # Frontend lockfile
│   └── tailwind.config.js                  # Tailwind CSS configuration
│
├── docs/                                   # Repository documentation
│   ├── architecture.md                     # Clean Architecture documentation
│   ├── api-integration.md                  # HMAC & Webhook integration specs
│   ├── deployment.md                       # Docker & Render deployment guide
│   ├── AGENTS.md                           # AI agent behavioral rules and repository guardrails
│   └── database/                           # Database baseline & design artifacts
│       └── Design/Artifacts/               # Archived live deployment manifests (v1)
│
├── .dockerignore                           # Root Docker ignore rules
├── .env.example                            # Safe environment variables template
├── .gitattributes                          # Git attributes
├── .gitignore                              # Comprehensive ignore rules (excluding tests/)
├── Dockerfile                              # Root container build definition
├── AlAmwaj.sln                             # Root solution file
├── README.md                               # Modern GitHub project overview
└── render.yaml                             # Render Cloud PaaS configuration
```

> [!NOTE]
> مجلد الاختبارات الآلية (`tests/`) محفوظ بالكامل محلياً لدى المطورين لأداء الفحوصات والتحقق، ومستثنى تماماً من المستودع السحابي عبر `.gitignore` لضمان خفة واستقلالية كود الإنتاج.

---

## 🔒 سياسة الأمان وإدارة الأسرار (Zero Secrets in Git Policy)

يلتزم المشروع بسياسة صارمة لمنع وجود أي أسرار أو بيانات حساسة داخل المستودع البرمجي:
- **خلو المستودع من الأسرار:** لا تحتوي ملفات `appsettings.json` أو `appsettings.Development.json` أو ملفات التوثيق على أي مفاتيح تشفير أو كلمات مرور أو سلاسل اتصال إنتاجية.
- **إدارة الإعدادات السحابية:** يتم تمرير كافة الإعدادات الحساسة عبر **متغيرات البيئة السحابية (Environment Variables)** في لوحة تحكم المنصة المستضيفة (مثل Render).

### أهم المتغيرات البيئية المطلوبة للتشغيل:
| المتغير (Variable) | الوصف | مثال لقيمة محلية تجريبية |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | بيئة التشغيل | `Development` |
| `ConnectionStrings__MYDB` | سلسلة اتصال قاعدة بيانات المتجر | `Host=localhost;Database=alamwaj_db;...` |
| `AlAmwajIntegration__SiteId` | معرّف الموقع في لوحة التحكم | `3` |
| `AlAmwajIntegration__SnapshotApiKey` | مفتاح سحب لقطات الحالة | `dev-alamwaj-snapshot-key-local-only` |
| `AlAmwajIntegration__WebhookKeyId` | معرّف مفتاح الويب هوك | `wh-key-dev-1` |
| `AlAmwajIntegration__WebhookSecret` | المفتاح السري لتوقيع HMAC | `dev-webhook-secret-min-32-chars-change-in-prod!` |

---

## 💻 التشغيل والتطوير المحلي (Local Development Guide)

### 1. المتطلبات المسبقة (Prerequisites)
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 18+](https://nodejs.org/)
- خادم [PostgreSQL](https://www.postgresql.org/) (أو قاعدة بيانات سحابية على Neon)

---

### 2. إعداد المتغيرات المحلية
قم بإنشاء ملف `.env` محلي اعتماداً على النموذج:
```bash
# على أنظمة Windows PowerShell
Copy-Item .env.example .env

# على أنظمة Linux / macOS
cp .env.example .env
```

---

### 3. تثبيت حزم الواجهة وتجميع أنماط Tailwind
```bash
cd AlAmwaj
npm install
npm run build:css
cd ..
```
> للمتابعة التلقائية وتحديث التنسيقات لحظياً أثناء التطوير:
> ```bash
> cd AlAmwaj
> npm run watch:css
> ```

---

### 4. بناء وتشغيل المتجر
```bash
# استعادة الحزم وبناء المشروع
dotnet restore
dotnet build AlAmwaj.sln

# تشغيل خادم التطوير
dotnet run --project AlAmwaj/AlAmwaj.csproj
```
افتح المتصفح على العنوان: `https://localhost:5001` أو `http://localhost:5000`.

---

### 5. تشغيل الاختبارات الآلية محلياً
```bash
dotnet test tests/AlAmwaj.Capabilities.Tests/AlAmwaj.Capabilities.Tests.csproj
```

---

## 👥 فريق العمل وحقوق الملكية (Team & Credits)

- **الجهة المطورة:** [LogiCore Team](https://github.com/LogiCore-Team)
- **المشروع:** محلات الأمواج للتجارة البحرية (Al-Amwaj Storefront)
- **الترخيص:** جميع الحقوق محفوظة © LogiCore Team & محلات الأمواج.
