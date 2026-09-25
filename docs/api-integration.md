# 🔌 دليل التكامل ونقاط الاتصال المشفرة (API & Integration Guide)

## 📌 نظرة عامة (Overview)

يعمل متجر **محلات الأمواج (Al-Amwaj Storefront - Site #3)** بتكامل ثنائي موثوق ومحمي مع لوحة التحكم المركزية **ControlPanel (`MultiSiteManager`)**:

1. **قناة الدفع اللحظي للفعاليات (Event-Driven Inbound Webhooks Push):**  
   استقبال إشعارات فورية مشفرة عند حدوث أي تعديل على حالة اشتراك المتجر أو الصلاحيات التجارية.
2. **قناة السحب والتسوية الدورية (Scheduled Snapshot Reconciliation Pull):**  
   سحب أحدث لقطة حالة عند إقلاع المتجر وبشكل دوري في الخلفية كل 30 دقيقة عبر واجهات REST API المشفرة لضمان التوافق الدائم حتى في حالات انقطاع الشبكة.

---

## 🔒 بروتوكول الأمان والتحقق الرقمي (HMAC-SHA256 Security Protocol)

كافة إشعارات الـ Webhooks الواردة من لوحة التحكم المركزية تخضع لتدقيق أمني صارم قبل معالجة أي محتوى:

### الترويسات الإلزامية في الطلب (HTTP Request Headers):
- `X-Signature`: التوقيع الرقمي السداسي عشري (Hex HMAC-SHA256) المحسوب على جسم الطلب الخام (`Raw Request Body`).
- `X-Timestamp`: الطابع الزمني للطلب بتنسيق ISO 8601 UTC.
- `X-Key-Id`: معرف مفتاح التوقيع المشترك (مثل `wh-key-dev-1` أو `wh-key-prod-1`).

### نافذة منع هجمات إعادة الإرسال (Replay Attack Prevention):
- يتم رفض أي طلب يتجاوز الفارق الزمني بين طابع الطلب وتوقيت الخادم المحلي **300 ثانية** (5 دقائق).

### التحقق من التوقيع (Constant-Time Verification):
- يتم احتساب توقيع HMAC ومقارنته باستخدام مقارنة ثابتة الزمن (`CryptographicOperations.FixedTimeEquals`) لمنع هجمات التوقيت (`Timing Attacks`).

---

## 🚀 نقاط استقبال الويب هوك (Inbound Webhook Endpoints)

### 1. استقبال تحديث حالة دورة حياة المتجر (Site Lifecycle State Webhook)

- **المسار:** `POST /api/integration/site-state`
- **نوع المحتوى:** `application/json`
- **الترويسات المطلوبة:** `X-Signature`, `X-Timestamp`, `X-Key-Id`
- **جسم الطلب (Request Payload):**
```json
{
  "siteId": 3,
  "status": "Active",
  "mode": "Production",
  "revision": 15,
  "timestamp": "2026-09-25T12:05:00Z"
}
```
- **سلوك المعالجة:**
  - يتم التحقق من أن `siteId == 3`.
  - إذا كان رقم المراجعة (`revision`) أقل من المراجعة المحفوظة حالياً، يُهمل الطلب لمنع ارتداد الحالات المتأخرة (`Out-of-order rejection`).
  - تحديث حالة المتجر المحلية فورياً وإبطال كاش الحالات.

---

### 2. استقبال تحديث القدرات والميزات الفعالة (Capabilities Webhook)

- **المسار:** `POST /api/integration/capabilities`
- **نوع المحتوى:** `application/json`
- **الترويسات المطلوبة:** `X-Signature`, `X-Timestamp`, `X-Key-Id`
- **جسم الطلب (Request Payload):**
```json
{
  "siteId": 3,
  "revision": 9,
  "effectiveCapabilities": {
    "M01_CATALOG": true,
    "M02_CART": true,
    "M03_CHECKOUT": true,
    "M04_PAYMENTS": false,
    "M05_OFFERS": true,
    "M06_NOTIFICATIONS": true,
    "M07_REVIEWS": false,
    "M08_ANALYTICS": true
  },
  "timestamp": "2026-09-25T12:05:00Z"
}
```
- **سلوك المعالجة:**
  - يتم استبدال جدول القدرات الفعالة بالذاكرة فورياً.
  - تطبيق سياسة **Fail-Closed**: عند تعطيل `M05_OFFERS` مثلاً، يتم فورياً حجب صفحة العروض وتصفير كافة الخصومات الترويجية في السلة والواجهة.

---

## 📡 قنوات السحب والتسوية الدورية (Snapshot Reconciliation Pull)

في الخلفية، يقوم عامل التسوية المجدول (`CapabilityReconciliationWorker`) بسحب أحدث لقطة من لوحة التحكم المركزية:

### 1. سحب لقطة حالة دورة حياة الموقع (Site State Snapshot)
```http
GET https://controlpanelsite-d7ta.onrender.com/api/v1/sites/3/snapshot
X-Snapshot-Api-Key: <Secure-Snapshot-Api-Key>
```
**استجابة الخادم (200 OK):**
```json
{
  "siteId": 3,
  "siteName": "متجر الأمواج",
  "domain": "https://al-amwaj.onrender.com",
  "lifecycleState": "Active",
  "operatingMode": "Production",
  "revision": 15,
  "expiresAtUtc": "2026-12-31T23:59:59Z",
  "generatedAtUtc": "2026-09-25T12:00:00Z"
}
```

### 2. سحب لقطة القدرات والميزات (Site Capabilities Snapshot)
```http
GET https://controlpanelsite-d7ta.onrender.com/api/v1/sites/3/capabilities
X-Snapshot-Api-Key: <Secure-Snapshot-Api-Key>
```
**استجابة الخادم (200 OK):**
```json
{
  "siteId": 3,
  "revision": 9,
  "calculatedAtUtc": "2026-09-25T12:00:00Z",
  "effectiveCapabilities": {
    "M01_CATALOG": true,
    "M02_CART": true,
    "M03_CHECKOUT": true,
    "M04_PAYMENTS": false,
    "M05_OFFERS": true,
    "M06_NOTIFICATIONS": true,
    "M07_REVIEWS": false,
    "M08_ANALYTICS": true
  }
}
```

---

## ⚙️ إعدادات التكامل في التكوين البرمجي (Configuration Schema)

```json
"AlAmwajIntegration": {
  "SiteId": 3,
  "ControlPanelBaseUrl": "https://controlpanelsite-d7ta.onrender.com/",
  "SnapshotApiKey": "dev-alamwaj-snapshot-key-local-only",
  "WebhookKeyId": "wh-key-dev-1",
  "WebhookSecret": "dev-webhook-secret-min-32-chars-change-in-prod!",
  "TimestampToleranceSeconds": 300,
  "ReconciliationIntervalMinutes": 30,
  "SnapshotHttpTimeoutSeconds": 10
}
```

> [!NOTE]
> في بيئة الإنتاج السحابي، يتم حقن هذه الإعدادات عبر متغيرات البيئة السرية في منصة Render مثل:  
> `AlAmwajIntegration__SnapshotApiKey` و `AlAmwajIntegration__WebhookSecret`.
