(function () {
    "use strict";

    var allowedTypes = ["image/jpeg", "image/png", "image/webp"];
    var maximumBytes = 80 * 1024;

    function hidden(name, value) {
        var input = document.createElement("input");
        input.type = "hidden";
        input.name = name;
        input.value = value;
        return input;
    }

    function initializeManager(manager) {
        var input = manager.querySelector("[data-image-input]");
        var list = manager.querySelector("[data-image-list]");
        var template = manager.querySelector("[data-image-template]");
        var error = manager.querySelector("[data-image-error]");
        var orderInput = manager.querySelector("[data-image-order]");
        var primaryInput = manager.querySelector("[data-primary-key]");
        var retainedFields = manager.querySelector("[data-retained-fields]");
        var removedFields = manager.querySelector("[data-removed-fields]");
        var prefix = manager.dataset.fieldPrefix;
        var removedIds = [];
        var nextNewId = 0;
        var items = Array.prototype.map.call(list.querySelectorAll("[data-image-item]"), function (element) {
            return { element: element, kind: "existing", id: element.dataset.imageId, primary: element.dataset.imagePrimary === "true", url: null, file: null, clientId: null };
        });

        function setError(message) { error.textContent = message || ""; }
        function key(item, newIndex) { return item.kind === "existing" ? "existing:" + item.id : "new:" + newIndex; }

        function updateAccessibleNames(item, index, total) {
            var position = "الصورة " + (index + 1) + " من " + total;
            var image = item.element.querySelector("img");
            if (image) image.alt = (item.kind === "new" ? "معاينة صورة جديدة، " : "صورة المنتج، ") + position;
            item.element.querySelector("[data-make-primary]").setAttribute("aria-label", "تعيين " + position + " كصورة رئيسية");
            item.element.querySelector("[data-move-before]").setAttribute("aria-label", "تحريك " + position + " إلى موضع سابق");
            item.element.querySelector("[data-move-after]").setAttribute("aria-label", "تحريك " + position + " إلى موضع لاحق");
            item.element.querySelector("[data-remove-image]").setAttribute("aria-label", "إزالة " + position);
        }

        function synchronize() {
            var transfer = new DataTransfer();
            var newIndex = 0;
            var keys = [];
            retainedFields.replaceChildren();
            removedFields.replaceChildren();
            items.forEach(function (item) {
                if (item.kind === "existing") {
                    retainedFields.appendChild(hidden(prefix + ".RetainedImageIds", item.id));
                    keys.push(key(item));
                } else {
                    transfer.items.add(item.file);
                    item.newIndex = newIndex;
                    keys.push(key(item, newIndex));
                    newIndex += 1;
                }
                list.appendChild(item.element);
                item.element.dataset.imagePrimary = item.primary ? "true" : "false";
                item.element.querySelector("[data-primary-badge]").hidden = !item.primary;
                item.element.querySelector("[data-make-primary]").setAttribute("aria-pressed", item.primary ? "true" : "false");
            });
            removedIds.forEach(function (id) { removedFields.appendChild(hidden(prefix + ".RemovedImageIds", id)); });
            input.files = transfer.files;
            orderInput.value = keys.join(",");
            var primaryIndex = items.findIndex(function (item) { return item.primary; });
            primaryInput.value = primaryIndex >= 0 ? keys[primaryIndex] : "";
            items.forEach(function (item, index) {
                updateAccessibleNames(item, index, items.length);
                item.element.querySelector("[data-move-before]").disabled = index === 0;
                item.element.querySelector("[data-move-after]").disabled = index === items.length - 1;
                item.element.querySelector("[data-remove-image]").disabled = items.length <= 1;
            });
            var preview = document.querySelector("[data-product-primary-preview]");
            var primary = items.find(function (item) { return item.primary; });
            if (preview) preview.src = primary ? primary.element.querySelector("img").src : preview.dataset.fallback;
            manager.dispatchEvent(new Event("change", { bubbles: true }));
        }

        function addFile(file) {
            var fragment = template.content.cloneNode(true);
            var element = fragment.querySelector("[data-image-item]");
            var url = URL.createObjectURL(file);
            element.querySelector("img").src = url;
            var item = { element: element, kind: "new", id: null, primary: items.length === 0, url: url, file: file, clientId: nextNewId++ };
            items.push(item);
        }

        input.addEventListener("change", function () {
            setError("");
            var files = Array.prototype.slice.call(input.files || []);
            for (var index = 0; index < files.length; index += 1) {
                if (items.length >= 3) { setError("يمكن إضافة ثلاث صور كحد أقصى."); break; }
                if (allowedTypes.indexOf(files[index].type) < 0) { setError("استخدم صورة JPG أو PNG أو WebP."); continue; }
                if (files[index].size > maximumBytes) { setError("يجب ألا يتجاوز حجم الصورة 80 كيلوبايت."); continue; }
                addFile(files[index]);
            }
            synchronize();
        });

        list.addEventListener("click", function (event) {
            var button = event.target.closest("button");
            var element = event.target.closest("[data-image-item]");
            if (!button || !element) return;
            var index = items.findIndex(function (item) { return item.element === element; });
            if (index < 0) return;
            if (button.matches("[data-make-primary]")) items.forEach(function (item, itemIndex) { item.primary = itemIndex === index; });
            if (button.matches("[data-move-before]") && index > 0) items.splice(index - 1, 0, items.splice(index, 1)[0]);
            if (button.matches("[data-move-after]") && index < items.length - 1) items.splice(index + 1, 0, items.splice(index, 1)[0]);
            if (button.matches("[data-remove-image]")) {
                if (items.length <= 1) { setError("لا يمكن إزالة الصورة الأخيرة."); return; }
                var removed = items.splice(index, 1)[0];
                if (removed.kind === "existing") removedIds.push(removed.id);
                if (removed.url) URL.revokeObjectURL(removed.url);
                removed.element.remove();
                if (removed.primary) items[0].primary = true;
            }
            synchronize();
        });

        window.addEventListener("beforeunload", function () { items.forEach(function (item) { if (item.url) URL.revokeObjectURL(item.url); }); });
        if (items.length && !items.some(function (item) { return item.primary; })) items[0].primary = true;
        synchronize();
    }

    function initializeForm() {
        var form = document.querySelector("[data-admin-product-form]");
        if (!form) return;
        var status = form.querySelector("[data-admin-form-status]");
        var submit = form.querySelector("[data-admin-submit]");
        var submitting = false;

        function snapshot() {
            return Array.prototype.map.call(form.elements, function (control) {
                if (!control.name || control.type === "submit") return "";
                if (control.type === "file") return Array.prototype.map.call(control.files || [], function (file) { return file.name + ":" + file.size + ":" + file.lastModified; }).join("|");
                if (control.type === "checkbox" || control.type === "radio") return control.name + "=" + (control.checked ? control.value : "");
                return control.name + "=" + control.value;
            }).join("\u001f");
        }
        var baseline = snapshot();
        function dirty() { return snapshot() !== baseline; }
        function updateStatus() { if (status) status.textContent = dirty() ? "لديك تغييرات غير محفوظة." : ""; }

        form.addEventListener("input", updateStatus);
        form.addEventListener("change", updateStatus);
        form.addEventListener("submit", function (event) {
            if (submitting) { event.preventDefault(); return; }
            if (!form.checkValidity()) return;
            submitting = true;
            if (submit) { submit.disabled = true; var label = submit.dataset.adminPendingLabel; if (label) submit.textContent = label; }
        });
        form.querySelectorAll("[data-form-cancel]").forEach(function (link) {
            link.addEventListener("click", function (event) { if (dirty() && !window.confirm("لديك تغييرات غير محفوظة. هل تريد المغادرة؟")) event.preventDefault(); });
        });
        window.addEventListener("beforeunload", function (event) { if (!submitting && dirty()) { event.preventDefault(); event.returnValue = ""; } });
        window.addEventListener("pageshow", function () { submitting = false; if (submit) submit.disabled = false; updateStatus(); });
        initializeRetail(form);
        updateStatus();
    }

    function initializeRetail(form) {
        var unit = form.querySelector("[data-stock-unit]");
        var volume = form.querySelector("[data-volume-field]");
        var toggle = form.querySelector("[data-retail-toggle]");
        var section = form.querySelector("[data-retail-prices]");
        var list = form.querySelector("[data-retail-list]");
        var template = form.querySelector("[data-retail-template]");
        if (!unit) return;
        function prefix() { return unit.name.slice(0, -"StockUnit".length); }
        function reindex() {
            if (!list) return;
            list.querySelectorAll("[data-retail-row]").forEach(function (row, index) {
                var base = prefix() + "RetailPrices[" + index + "]";
                var size = row.querySelector("[name$='.SizeMl'],[data-retail-size]");
                var price = row.querySelector("[name$='.Price'],[data-retail-price]");
                var active = row.querySelector("input[type='checkbox']");
                var id = row.querySelector("[data-retail-id]");
                var inactive = row.querySelector("[data-retail-active-false]");
                row.setAttribute("role", "group");
                row.setAttribute("aria-label", "سعر التجزئة " + (index + 1));
                if (id) id.name = base + ".Id";
                if (size) { size.name = base + ".SizeMl"; size.required = toggle.checked; }
                if (price) { price.name = base + ".Price"; price.required = toggle.checked; }
                if (active) active.name = base + ".IsActive";
                if (inactive) inactive.name = base + ".IsActive";
                row.querySelector("[data-remove-retail]")?.setAttribute("aria-label", "إزالة سعر التجزئة " + (index + 1));
            });
        }
        function sync() { var isMl = unit.value === "Ml"; if (volume) volume.hidden = !isMl; if (toggle) { toggle.closest("label").hidden = !isMl; if (!isMl) toggle.checked = false; } if (section) section.hidden = !(isMl && toggle.checked); reindex(); }
        unit.addEventListener("change", sync);
        if (toggle) toggle.addEventListener("change", sync);
        form.querySelector("[data-add-retail]")?.addEventListener("click", function () { list.appendChild(template.content.cloneNode(true)); reindex(); });
        list?.addEventListener("click", function (event) { var button = event.target.closest("[data-remove-retail]"); if (button) { button.closest("[data-retail-row]").remove(); reindex(); } });
        sync();
    }

    document.querySelectorAll("[data-product-images]").forEach(initializeManager);
    window.AdminProductForm = { initialize: initializeForm };
}());
