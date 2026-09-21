(function () {
    "use strict";

    var allowedExtensions = ["jpg", "jpeg", "png", "webp"];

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
        var maximumSourceBytes = Number(manager.dataset.maxSourceBytes);
        var removedIds = Array.prototype.map.call(removedFields.querySelectorAll("input"), function (field) { return field.value; });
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
            if (items.length && !items.some(function (item) { return item.primary; })) items[0].primary = true;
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
                item.element.querySelector("[data-remove-image]").disabled = false;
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
                var extension = files[index].name.split(".").pop().toLowerCase();
                if (allowedExtensions.indexOf(extension) < 0) { setError("استخدم صورة JPG أو PNG أو WebP."); continue; }
                if (Number.isFinite(maximumSourceBytes) && maximumSourceBytes > 0 && files[index].size > maximumSourceBytes) {
                    setError("يتجاوز حجم ملف المصدر الحد الآمن المسموح به.");
                    continue;
                }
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
                var removed = items.splice(index, 1)[0];
                if (removed.kind === "existing") removedIds.push(removed.id);
                if (removed.url) URL.revokeObjectURL(removed.url);
                removed.element.remove();
                if (removed.primary && items.length) items[0].primary = true;
            }
            synchronize();
        });

        window.addEventListener("beforeunload", function () { items.forEach(function (item) { if (item.url) URL.revokeObjectURL(item.url); }); });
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
        updateStatus();
    }

    document.querySelectorAll("[data-product-images]").forEach(initializeManager);
    window.AdminProductForm = { initialize: initializeForm };
}());
