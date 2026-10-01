namespace AlAmwaj.Application.Common.Models{
    public class StoreSettings
    {
        public int Id { get; set; }

        // ============================================
        // 1. معلومات المتجر المعتمدة (Approved Store Info)
        // ============================================
        public string StoreName { get; set; } = "محلات الأمواج";
        public string StoreDescription { get; set; } = "محلات الأمواج لمعدات الاصطياد والرحلات البحرية بالجملة والتجزئة";
        public string StoreLogoUrl { get; set; } = "/images/al-amwaj-logo.webp";

        // ============================================
        // 2. العملة والتسعير المعتمدة (Approved Currency & Pricing)
        // ============================================
        public string CurrencyCode { get; set; } = "YER";
        public string PriceDisplaySetting { get; set; } = "SymbolAfter";

        // ============================================
        // 3. بيانات التواصل المعتمدة (Approved Contact Info)
        // ============================================
        public string? WhatsAppNumber { get; set; }
        public string? LandlinePhone { get; set; }

        // ============================================
        // حقول متوافقة تاريخياً (Legacy Compat Fields)
        // ============================================
        public string? ContactEmail { get; set; } = "";
        public string? InstagramLink { get; set; } = "";
        public string? TwitterLink { get; set; } = "";
        public string? TikTokLink { get; set; } = "";

        // ============================================
        // 2. إعدادات الواجهة (Storefront Settings)
        // ============================================
        public string? BrandsMarquee { get; set; } = "Shimano, Daiwa, Penn, Rapala, Mustad, Garmin, Abu Garcia";
        
        public int? FeaturedCategoryId { get; set; }
        
        public string? HeroMarketingText { get; set; } = "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين";
        
        public string? HeroMarketingDesc { get; set; } = "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية، بأسعار منافسة للأفراد والمحلات بالجملة والتجزئة.";

        // ============================================
        // 2.1 شرائح البانر الرئيسي (Hero Slides Settings)
        // ============================================
        public List<HeroSlideSetting> HeroSlides { get; set; } = new();

        public static List<HeroSlideSetting> GetDefaultHeroSlides()
        {
            return new List<HeroSlideSetting>
            {
                new()
                {
                    Id = 1,
                    PillText = "متجر الأمواج الأول | تجهيز رحلات الصيد ومعدات المحترفين",
                    PillPulseColor = "bg-emerald-400",
                    TitleWhite = "عُدّة الصيد الاحترافية",
                    TitleAccent = "بأعلى معايير الجودة والاعتمادية",
                    TitleAccentColor = "#38BDF8",
                    Description = "وجهتكم المتكاملة لأجود قصبات وبكرات وخيوط الصيد الأصلية من أشهر الماركات العالمية بأسعار منافسة.",
                    CtaText = "استكشف المنتجات",
                    CtaHref = "/Products",
                    ImageUrl = "/images/hero-banner.webp",
                    IsActive = true,
                    DisplayOrder = 1
                },
                new()
                {
                    Id = 2,
                    PillText = "أقوى الماركات العالمية | وكالات أصلية معتمدة",
                    PillPulseColor = "bg-sky-400",
                    TitleWhite = "تشكيلة مختارة ومميزة",
                    TitleAccent = "أصالة وجودة تدوم",
                    TitleAccentColor = "#38BDF8",
                    Description = "اكتشف باقة من أرقى معدات الصيد البحرية المختارة بعناية لتلبي احتياجات المحترفين والهواة.",
                    CtaText = "تصفح المنتجات",
                    CtaHref = "/Products",
                    ImageUrl = "/images/hero-banner-2.webp",
                    IsActive = true,
                    DisplayOrder = 2
                },
                new()
                {
                    Id = 3,
                    PillText = "خدمة التوصيل السريع لجميع المناطق",
                    PillPulseColor = "bg-emerald-400",
                    TitleWhite = "تسوق بثقة وأمان",
                    TitleAccent = "أفضل الأسعار وخدمة متميزة",
                    TitleAccentColor = "#34D399",
                    Description = "نوفر لك تجربة تسوق سهلة ومريحة مع خيارات دفع متعددة ودعم متواصل لتجهيز رحلتك القادمة.",
                    CtaText = "تسوق الآن",
                    CtaHref = "/Products",
                    ImageUrl = "/images/hero-banner-3.webp",
                    IsActive = true,
                    DisplayOrder = 3
                }
            };
        }

        // ============================================
        // 3. الشحن والدفع (Shipping & Payments)
        // ============================================
        public string? OmqiPaymentName { get; set; } = "العمقي";
        public string? OmqiAccountName { get; set; } = "محلات الأمواج لتجارة أدوات الصيد";
        public string? OmqiAccountNumber { get; set; } = "";

        public string? BusairiPaymentName { get; set; } = "البسيري";
        public string? BusairiAccountName { get; set; } = "محلات الأمواج لتجارة أدوات الصيد";
        public string? BusairiAccountNumber { get; set; } = "";

        public string? BinDowalPaymentName { get; set; } = "بن دول";
        public string? BinDowalAccountName { get; set; } = "محلات الأمواج لتجارة أدوات الصيد";
        public string? BinDowalAccountNumber { get; set; } = "";

        public string? OtherPaymentName { get; set; } = "أخرى";
        public string? OtherPaymentInstructions { get; set; } = "سيتم التواصل معك هاتفياً للاتفاق على طريقة الدفع المناسبة";

        public List<PaymentMethodSetting> AdditionalPaymentMethods { get; set; } = new();
    }

    public class HeroSlideSetting
    {
        public int Id { get; set; }
        public string? PillText { get; set; }
        public string? PillPulseColor { get; set; } = "bg-emerald-400";
        public string TitleWhite { get; set; } = string.Empty;
        public string? TitleAccent { get; set; }
        public string? TitleAccentColor { get; set; } = "#38BDF8";
        public string? Description { get; set; }
        public string? CtaText { get; set; } = "استكشف المنتجات";
        public string? CtaHref { get; set; } = "/Products";
        public string? ImageUrl { get; set; }
        public bool IsActive { get; set; } = true;
        public int DisplayOrder { get; set; }
    }

    public class PaymentMethodSetting
    {
        public int? Id { get; set; }

        public string? Type { get; set; }

        public string? Name { get; set; }

        public string? AccountHolderName { get; set; }

        public string? AccountNumber { get; set; }

        public string? Instructions { get; set; }

        public bool IsActive { get; set; } = true;

        public bool Delete { get; set; }
    }
}

