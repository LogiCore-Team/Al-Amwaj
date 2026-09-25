/**
 * Al-Amwaj (محلات الأمواج) — Admin Promotions Interactive Script
 * Pure Vanilla JS adhering to DESIGN-SYSTEM.md & AGENTS.md
 */

document.addEventListener("DOMContentLoaded", function () {
    // -------------------------------------------------------------------------
    // 1. INDEX PAGE: Direct Status Toggle (AJAX)
    // -------------------------------------------------------------------------
    const toggleForms = document.querySelectorAll(".toggle-status-form");
    toggleForms.forEach(function (form) {
        form.addEventListener("submit", function (e) {
            e.preventDefault();
            const btn = form.querySelector("button");
            if (btn) btn.disabled = true;

            const formData = new FormData(form);
            fetch(form.action, {
                method: "POST",
                body: formData,
                headers: {
                    "X-Requested-With": "XMLHttpRequest"
                }
            })
            .then(function (res) { return res.json(); })
            .then(function (data) {
                if (data && data.success) {
                    window.location.reload();
                } else {
                    alert((data && data.message) || "حدث خطأ أثناء تغيير حالة العرض");
                    if (btn) btn.disabled = false;
                }
            })
            .catch(function () {
                form.submit();
            });
        });
    });

    // -------------------------------------------------------------------------
    // 2. CREATE / EDIT PAGE: Type & Field Visibility
    // -------------------------------------------------------------------------
    const typeSelect = document.getElementById("promotionTypeSelect");
    const discountGroup = document.getElementById("discountValueGroup");
    const discountLabel = document.getElementById("discountValueLabel");
    const minAmountGroup = document.getElementById("minimumAmountGroup");
    const buyQtyGroup = document.getElementById("buyQtyGroup");
    const freeQtyGroup = document.getElementById("freeQtyGroup");
    const offerPriceGroup = document.getElementById("offerPriceGroup");
    const offerPriceLabel = document.getElementById("offerPriceLabel");
    const spendDiscountTypeGroup = document.getElementById("spendDiscountTypeGroup");
    const currencySymbol = typeSelect?.closest("form")?.dataset.currencySymbol || "ر.ي";

    function updateTypeFields() {
        if (!typeSelect) return;
        const val = typeSelect.value;
        if (discountGroup) discountGroup.classList.add("hidden");
        if (minAmountGroup) minAmountGroup.classList.add("hidden");
        if (buyQtyGroup) buyQtyGroup.classList.add("hidden");
        if (freeQtyGroup) freeQtyGroup.classList.add("hidden");
        if (offerPriceGroup) offerPriceGroup.classList.add("hidden");
        if (spendDiscountTypeGroup) spendDiscountTypeGroup.classList.add("hidden");

        if (val === "Percentage") {
            if (discountGroup) discountGroup.classList.remove("hidden");
            if (discountLabel) discountLabel.innerHTML = 'نسبة الخصم (%) <span class="text-danger" style="color:#D93025;">*</span>';
        } else if (val === "FixedAmount") {
            if (discountGroup) discountGroup.classList.remove("hidden");
            if (discountLabel) discountLabel.innerHTML = `مبلغ الخصم (${currencySymbol}) <span class="text-danger" style="color:#D93025;">*</span>`;
        } else if (val === "BuyXGetY") {
            if (buyQtyGroup) buyQtyGroup.classList.remove("hidden");
            if (freeQtyGroup) freeQtyGroup.classList.remove("hidden");
        } else if (val === "QuantityPrice") {
            if (buyQtyGroup) buyQtyGroup.classList.remove("hidden");
            if (offerPriceGroup) offerPriceGroup.classList.remove("hidden");
            if (offerPriceLabel) {
                offerPriceLabel.innerHTML = `إجمالي سعر الباقة للكمية المحددة (${currencySymbol}) <span class="text-danger" style="color:#D93025;">*</span>`;
            }
        } else if (val === "SpendAmount") {
            if (minAmountGroup) minAmountGroup.classList.remove("hidden");
            if (discountGroup) discountGroup.classList.remove("hidden");
            if (spendDiscountTypeGroup) spendDiscountTypeGroup.classList.remove("hidden");
            if (discountLabel) discountLabel.innerHTML = 'قيمة خصم حد الشراء <span class="text-danger" style="color:#D93025;">*</span>';
        }
    }

    if (typeSelect) {
        typeSelect.addEventListener("change", updateTypeFields);
        updateTypeFields();
    }

    // -------------------------------------------------------------------------
    // 3. TARGETING SCOPE & MODALS
    // -------------------------------------------------------------------------
    const targetCards = document.querySelectorAll(".target-option-card");
    const targetRadios = document.querySelectorAll('input[name="TargetType"]');
    const productPickerContainer = document.getElementById("productPickerContainer");
    const categoryPickerContainer = document.getElementById("categoryPickerContainer");

    function updateTargetVisibility() {
        const checkedRadio = document.querySelector('input[name="TargetType"]:checked');
        const selectedVal = checkedRadio ? checkedRadio.value : "All";

        targetCards.forEach(card => {
            if (card.dataset.target === selectedVal) {
                card.classList.add("active");
            } else {
                card.classList.remove("active");
            }
        });

        if (productPickerContainer) {
            productPickerContainer.classList.toggle("hidden", selectedVal !== "Products");
        }
        if (categoryPickerContainer) {
            categoryPickerContainer.classList.toggle("hidden", selectedVal !== "Categories");
        }
    }

    targetRadios.forEach(radio => radio.addEventListener("change", updateTargetVisibility));

    targetCards.forEach(card => {
        card.addEventListener("click", function (e) {
            if (e.target.closest("button") || e.target.closest("input")) return;
            const radio = this.querySelector('input[type="radio"]');
            if (radio) {
                radio.checked = true;
                updateTargetVisibility();
            }
        });
    });

    // Modal helpers (pure Vanilla JS)
    function openModal(modalId) {
        const modal = document.getElementById(modalId);
        if (modal) {
            modal.classList.add("is-open");
            document.body.style.overflow = "hidden";
        }
    }

    function closeModal(modalId) {
        const modal = document.getElementById(modalId);
        if (modal) {
            modal.classList.remove("is-open");
            document.body.style.overflow = "";
        }
    }

    // Close on backdrop or close button
    document.querySelectorAll(".promo-modal-backdrop").forEach(backdrop => {
        backdrop.addEventListener("click", function (e) {
            if (e.target === this || e.target.closest("[data-modal-close]")) {
                closeModal(this.id);
                updateProductUI();
                updateCategoryUI();
            }
        });
    });

    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape") {
            document.querySelectorAll(".promo-modal-backdrop.is-open").forEach(m => {
                closeModal(m.id);
                updateProductUI();
                updateCategoryUI();
            });
        }
    });

    const openProdModalBtns = document.querySelectorAll("[data-open-modal='productSelectModal']");
    openProdModalBtns.forEach(btn => {
        btn.addEventListener("click", () => {
            const r = document.getElementById("targetProducts");
            if (r) { r.checked = true; updateTargetVisibility(); }
            openModal("productSelectModal");
        });
    });

    const openCatModalBtns = document.querySelectorAll("[data-open-modal='categorySelectModal']");
    openCatModalBtns.forEach(btn => {
        btn.addEventListener("click", () => {
            const r = document.getElementById("targetCategories");
            if (r) { r.checked = true; updateTargetVisibility(); }
            openModal("categorySelectModal");
        });
    });

    // -------------------------------------------------------------------------
    // 4. CHECKBOXES, COUNTERS & CHIPS
    // -------------------------------------------------------------------------
    const prodCountBadge = document.getElementById("selectedProductCountBadge");
    const catCountBadge = document.getElementById("selectedCategoryCountBadge");
    const targetProdCardBadge = document.getElementById("targetProductsCardBadge");
    const targetCatCardBadge = document.getElementById("targetCategoriesCardBadge");
    const modalProdBadge = document.getElementById("modalProductCountBadge");
    const modalCatBadge = document.getElementById("modalCategoryCountBadge");
    const modalSelectedProdSummary = document.getElementById("modalSelectedCountSummary");
    const modalSelectedCatSummary = document.getElementById("modalSelectedCategoryCountSummary");

    const prodChipsContainer = document.getElementById("selectedProductsChipsList");
    const catChipsContainer = document.getElementById("selectedCategoriesChipsList");
    const prodEmptyChipsState = document.getElementById("productEmptyChipsState");
    const catEmptyChipsState = document.getElementById("categoryEmptyChipsState");

    function updateProductUI() {
        const checkedBoxes = Array.from(document.querySelectorAll(".product-checkbox:checked"));
        const count = checkedBoxes.length;

        if (prodCountBadge) prodCountBadge.textContent = `${count} محدد`;
        if (targetProdCardBadge) targetProdCardBadge.textContent = `${count} محدد`;
        if (modalProdBadge) modalProdBadge.textContent = `${count} محدد`;
        if (modalSelectedProdSummary) modalSelectedProdSummary.textContent = count;

        document.querySelectorAll(".product-item-row").forEach(row => {
            const cb = row.querySelector(".product-checkbox");
            row.classList.toggle("is-selected", cb && cb.checked);
        });

        if (prodChipsContainer) {
            prodChipsContainer.innerHTML = "";
            if (count === 0) {
                if (prodEmptyChipsState) prodEmptyChipsState.classList.remove("hidden");
                prodChipsContainer.classList.add("hidden");
            } else {
                if (prodEmptyChipsState) prodEmptyChipsState.classList.add("hidden");
                prodChipsContainer.classList.remove("hidden");

                checkedBoxes.forEach(cb => {
                    const row = cb.closest(".product-item-row");
                    if (!row) return;
                    const id = row.dataset.id;
                    const name = row.dataset.displayName || "";
                    const price = row.dataset.price || "";

                    const chip = document.createElement("div");
                    chip.className = "selected-chip";
                    chip.innerHTML = `
                        <span style="font-weight:600;">${name}</span>
                        <span style="color:#1B5FA8; font-size:0.75rem;">(${price} ${currencySymbol})</span>
                        <button type="button" class="btn-remove-chip" data-remove-id="${id}" title="إلغاء هذا المنتج">
                            ✕
                        </button>
                    `;
                    prodChipsContainer.appendChild(chip);
                });
            }
        }
    }

    function updateCategoryUI() {
        const checkedBoxes = Array.from(document.querySelectorAll(".category-checkbox:checked"));
        const count = checkedBoxes.length;

        if (catCountBadge) catCountBadge.textContent = `${count} محدد`;
        if (targetCatCardBadge) targetCatCardBadge.textContent = `${count} محدد`;
        if (modalCatBadge) modalCatBadge.textContent = `${count} محدد`;
        if (modalSelectedCatSummary) modalSelectedCatSummary.textContent = count;

        document.querySelectorAll(".category-item-row").forEach(row => {
            const cb = row.querySelector(".category-checkbox");
            row.classList.toggle("is-selected", cb && cb.checked);
        });

        if (catChipsContainer) {
            catChipsContainer.innerHTML = "";
            if (count === 0) {
                if (catEmptyChipsState) catEmptyChipsState.classList.remove("hidden");
                catChipsContainer.classList.add("hidden");
            } else {
                if (catEmptyChipsState) catEmptyChipsState.classList.add("hidden");
                catChipsContainer.classList.remove("hidden");

                checkedBoxes.forEach(cb => {
                    const row = cb.closest(".category-item-row");
                    if (!row) return;
                    const id = row.dataset.id;
                    const name = row.dataset.displayName || "";

                    const chip = document.createElement("div");
                    chip.className = "selected-chip";
                    chip.innerHTML = `
                        <span style="font-weight:600;">${name}</span>
                        <button type="button" class="btn-remove-chip" data-remove-cat-id="${id}" title="إلغاء هذا التصنيف">
                            ✕
                        </button>
                    `;
                    catChipsContainer.appendChild(chip);
                });
            }
        }
    }

    // Modal item clicks
    document.addEventListener("click", function (e) {
        const row = e.target.closest(".modal-item-row");
        if (row) {
            const cb = row.querySelector(".product-checkbox, .category-checkbox");
            if (cb && e.target !== cb && !e.target.closest("label")) {
                e.preventDefault();
                cb.checked = !cb.checked;
                cb.dispatchEvent(new Event("change", { bubbles: true }));
            }
        }

        // Chip removals
        const removeProdBtn = e.target.closest("[data-remove-id]");
        if (removeProdBtn) {
            const id = removeProdBtn.dataset.removeId;
            const cb = document.getElementById(`prod_${id}`);
            if (cb) {
                cb.checked = false;
                updateProductUI();
            }
        }

        const removeCatBtn = e.target.closest("[data-remove-cat-id]");
        if (removeCatBtn) {
            const id = removeCatBtn.dataset.removeCatId;
            const cb = document.getElementById(`cat_${id}`);
            if (cb) {
                cb.checked = false;
                updateCategoryUI();
            }
        }
    });

    document.addEventListener("change", function (e) {
        if (e.target.classList.contains("product-checkbox")) {
            updateProductUI();
        } else if (e.target.classList.contains("category-checkbox")) {
            updateCategoryUI();
        }
    });

    // Deselect All / Clear Buttons
    const deselectProdBtns = document.querySelectorAll("#deselectAllProductsBtn, #modalDeselectAllProducts");
    deselectProdBtns.forEach(btn => btn.addEventListener("click", function () {
        document.querySelectorAll(".product-checkbox").forEach(cb => cb.checked = false);
        updateProductUI();
    }));

    const deselectCatBtns = document.querySelectorAll("#deselectAllCategoriesBtn, #modalDeselectAllCategories");
    deselectCatBtns.forEach(btn => btn.addEventListener("click", function () {
        document.querySelectorAll(".category-checkbox").forEach(cb => cb.checked = false);
        updateCategoryUI();
    }));

    // Select All Visible in Modal
    const selectAllProdBtn = document.getElementById("modalSelectAllProducts");
    if (selectAllProdBtn) {
        selectAllProdBtn.addEventListener("click", function () {
            document.querySelectorAll(".product-item-row").forEach(row => {
                if (row.style.display !== "none") {
                    const cb = row.querySelector(".product-checkbox");
                    if (cb) cb.checked = true;
                }
            });
            updateProductUI();
        });
    }

    const selectAllCatBtn = document.getElementById("modalSelectAllCategories");
    if (selectAllCatBtn) {
        selectAllCatBtn.addEventListener("click", function () {
            document.querySelectorAll(".category-item-row").forEach(row => {
                if (row.style.display !== "none") {
                    const cb = row.querySelector(".category-checkbox");
                    if (cb) cb.checked = true;
                }
            });
            updateCategoryUI();
        });
    }

    // Modal Live Filtering
    const modalProdSearch = document.getElementById("modalProductSearch");
    const modalCatFilter = document.getElementById("modalCategoryFilter");
    const modalProdEmptyState = document.getElementById("modalProductEmptyState");

    function filterModalProducts() {
        const query = (modalProdSearch ? modalProdSearch.value : "").toLowerCase().trim();
        const cat = (modalCatFilter ? modalCatFilter.value : "").toLowerCase().trim();
        let visibleCount = 0;

        document.querySelectorAll(".product-item-row").forEach(row => {
            const name = row.dataset.name || "";
            const rowCat = row.dataset.cat || "";
            const visible = name.includes(query) && (!cat || rowCat.includes(cat));
            row.style.display = visible ? "flex" : "none";
            if (visible) visibleCount++;
        });

        if (modalProdEmptyState) {
            modalProdEmptyState.classList.toggle("hidden", visibleCount > 0);
        }
    }

    if (modalProdSearch) {
        modalProdSearch.addEventListener("input", filterModalProducts);
        modalProdSearch.addEventListener("keydown", e => { if (e.key === "Enter") e.preventDefault(); });
    }
    if (modalCatFilter) {
        modalCatFilter.addEventListener("change", filterModalProducts);
    }

    const modalCatSearch = document.getElementById("modalCategorySearch");
    const modalCatEmptyState = document.getElementById("modalCategoryEmptyState");

    function filterModalCategories() {
        const query = (modalCatSearch ? modalCatSearch.value : "").toLowerCase().trim();
        let visibleCount = 0;

        document.querySelectorAll(".category-item-row").forEach(row => {
            const name = row.dataset.name || "";
            const visible = name.includes(query);
            row.style.display = visible ? "flex" : "none";
            if (visible) visibleCount++;
        });

        if (modalCatEmptyState) {
            modalCatEmptyState.classList.toggle("hidden", visibleCount > 0);
        }
    }

    if (modalCatSearch) {
        modalCatSearch.addEventListener("input", filterModalCategories);
        modalCatSearch.addEventListener("keydown", e => { if (e.key === "Enter") e.preventDefault(); });
    }

    // Initial executions
    updateTargetVisibility();
    updateProductUI();
    updateCategoryUI();
});
