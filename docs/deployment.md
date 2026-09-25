# 🚀 دليل التشغيل والنشر السحابي (Deployment Guide)

## 📌 نظرة عامة (Overview)

تم إعداد ونشر متجر **محلات الأمواج (`Al-Amwaj`)** كحاوية سحابية مستقلة وخفيفة الوزن ومؤمنة بالكامل وجاهزة للعمل على منصة **Render** أو **Docker** أو أي بيئة سحابية تدعم تشغيل حاويات ASP.NET Core 9.

---

## 🐳 النشر عبر Docker (Containerization)

يعتمد المشروع على ملف [`Dockerfile`](../Dockerfile) متعدد المراحل (Multi-Stage Build) لتقليل حجم الصورة النهائية إلى الحد الأدنى وتأمين بيئة التشغيل:

```dockerfile
# مرحلة البناء والتجميع
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# نسخ ملف المشروع واستعادة التبعيات
COPY ["AlAmwaj/AlAmwaj.csproj", "AlAmwaj/"]
RUN dotnet restore "AlAmwaj/AlAmwaj.csproj"

# نسخ كافة الملفات وبناء ونشر المشروع
COPY . .
WORKDIR "/src/AlAmwaj"
RUN dotnet publish "AlAmwaj.csproj" -c Release -o /app/publish /p:UseAppHost=false

# مرحلة التشغيل والإنتاج
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "AlAmwaj.dll"]
```

---

## ☁️ النشر على منصة Render (Render PaaS)

المستودع مجهز بملف البنية التحتية البرمجية [`render.yaml`](../render.yaml):

### خطوات النشر على Render:
1. أنشئ **Web Service** جديدة في لوحة تحكم Render.
2. اربط مستودع GitHub: `LogiCore-Team/Al-Amwaj`.
3. اختر بيئة التشغيل: **Docker**.
4. حدد المنفذ (Port): `10000`.
5. في قسم **Environment Variables**، قم بضبط المتغيرات السرية الموضحة أدناه.

---

## 🔐 جدول متغيرات البيئة السرية (Environment Variables)

> [!CAUTION]
> لا تقم مطلقاً برفع أي مفاتيح تشفير أو كلمات مرور أو سلاسل اتصال إنتاجية إلى Git. اضبط هذه المتغيرات داخل لوحة تحكم الخادم السحابي مباشرة.

| المتغير السحابي (Environment Variable) | الوصف الهندسي | مثال للقيمة الإنتاجية |
| :--- | :--- | :--- |
| `ASPNETCORE_ENVIRONMENT` | بيئة التشغيل | `Production` |
| `PORT` | منفذ الاستماع داخل الحاوية | `10000` |
| `PublicUrl__BaseUrl` | النطاق العام للمتجر | `https://al-amwaj.onrender.com/` |
| `ConnectionStrings__MYDB` | سلسلة اتصال قاعدة بيانات المتجر (Neon PostgreSQL) | `Host=ep-xxx.neon.tech;Database=neondb;Username=user;Password=pass;SSL Mode=Require;Trust Server Certificate=true` |
| `ConnectionStrings__User` | سلسلة اتصال قاعدة بيانات المستخدمين | `Host=ep-xxx.neon.tech;Database=neondb;Username=user;Password=pass;SSL Mode=Require;Trust Server Certificate=true` |
| `ConnectionStrings__UsersConnection` | سلسلة اتصال مصادقة المستخدمين | `Host=ep-xxx.neon.tech;Database=neondb;Username=user;Password=pass;SSL Mode=Require;Trust Server Certificate=true` |
| `AlAmwajIntegration__SiteId` | المعرف الرقمي لمتجر الأمواج في لوحة التحكم | `3` |
| `AlAmwajIntegration__ControlPanelBaseUrl` | رابط لوحة التحكم المركزية | `https://controlpanelsite-d7ta.onrender.com/` |
| `AlAmwajIntegration__SnapshotApiKey` | المفتاح السري لسحب لقطات الحالة | `prod-snapshot-api-key-64-characters-long` |
| `AlAmwajIntegration__WebhookKeyId` | معرف مفتاح الـ Webhook المشترك | `wh-key-prod-1` |
| `AlAmwajIntegration__WebhookSecret` | المفتاح السري لتوقيع HMAC-SHA256 (32 بايت على الأقل) | `prod-hmac-webhook-secret-min-32-chars-long!` |
| `Uploadcare__PublicKey` | المفتاح العام لخدمة رفع الصور الخارجية | `uploadcare_public_key` |
| `Authentication__Google__ClientId` | معرّف تطبيق Google OAuth | `google_client_id` |
| `Authentication__Google__ClientSecret` | المفتاح السري لتطبيق Google OAuth | `google_client_secret` |
| `Email__FromAddress` | البريد الإلكتروني للارسال | `noreply@alamwaj-store.com` |
| `Email__Smtp__Host` | عنوان خادم SMTP | `smtp.gmail.com` |
| `Email__Smtp__Port` | منفذ SMTP | `587` |
| `Email__Smtp__UserName` | اسم مستخدم SMTP | `store@gmail.com` |
| `Email__Smtp__Password` | كلمة مرور SMTP | `app_password` |
| `Encryption__Key` | مفتاح تشفير الجلسات والبيانات الحساسة (32 حرف) | `secure_32_bytes_key_here` |
| `Encryption__IV` | متجه التهيئة للتشفير (16 حرف) | `secure_16_bytes_iv` |

---

## 🗄️ ترحيلات قواعد البيانات (Database Migrations)

يعتمد المتجر على سياقين لقاعدة البيانات عبر **Entity Framework Core**:
1. `NeondbContext` (Store Catalog & Orders): مساحة الترحيلات `AlAmwaj.Migrations`.
2. `UsersDbContext` (Identity & Auth): مساحة الترحيلات `AlAmwaj.Data.Migrations`.

### تطبيق الترحيلات محلياً:
```bash
# تحديث ترحيلات متجر الأمواج
dotnet ef database update --project AlAmwaj/AlAmwaj.csproj --context NeondbContext

# تحديث ترحيلات المصادقة والمستخدمين
dotnet ef database update --project AlAmwaj/AlAmwaj.csproj --context UsersDbContext
```
