/**
 * Admin Settings Center
 * Accessible tab switching, logo preview, validation routing, and dirty state.
 */
(function () {
    'use strict';

    const page = document.querySelector('[data-admin-settings-page]');
    if (!page) return;

    const tabs = Array.from(page.querySelectorAll('[data-settings-tab]'));
    const panels = Array.from(page.querySelectorAll('[data-settings-panel]'));

    function activateTab(targetId, options) {
        const settings = options || {};
        const activeTab = tabs.find((tab) => tab.dataset.settingsTab === targetId);
        const activePanel = panels.find((panel) => panel.dataset.settingsPanel === targetId);
        if (!activeTab || !activePanel) return;

        tabs.forEach((tab) => {
            const isActive = tab === activeTab;
            tab.setAttribute('aria-selected', isActive ? 'true' : 'false');
            tab.setAttribute('tabindex', isActive ? '0' : '-1');
            tab.classList.toggle('is-active', isActive);
        });

        panels.forEach((panel) => {
            panel.hidden = panel !== activePanel;
        });

        if (settings.focusTab) activeTab.focus();
        if (settings.focusPanel) activePanel.focus();
    }

    tabs.forEach((tab, index) => {
        tab.addEventListener('click', () => activateTab(tab.dataset.settingsTab));
        tab.addEventListener('keydown', (event) => {
            let nextIndex;
            if (event.key === 'ArrowLeft') nextIndex = (index + 1) % tabs.length;
            if (event.key === 'ArrowRight') nextIndex = (index - 1 + tabs.length) % tabs.length;
            if (event.key === 'Home') nextIndex = 0;
            if (event.key === 'End') nextIndex = tabs.length - 1;
            if (nextIndex === undefined) return;

            event.preventDefault();
            activateTab(tabs[nextIndex].dataset.settingsTab, { focusTab: true });
        });
    });

    const firstInvalidField = page.querySelector('.input-validation-error, .field-validation-error:not(:empty)');
    const invalidPanel = firstInvalidField?.closest('[data-settings-panel]');
    if (invalidPanel) activateTab(invalidPanel.dataset.settingsPanel);

    const logoInput = page.querySelector('[data-logo-input]');
    const logoPreview = page.querySelector('[data-logo-preview]');
    const logoFallback = logoPreview?.dataset.logoFallback || '/images/al-amwaj-logo.webp';

    function updateLogoPreview() {
        if (!logoPreview) return;
        logoPreview.src = logoInput?.value.trim() || logoFallback;
    }

    if (logoInput && logoPreview) {
        logoInput.addEventListener('input', updateLogoPreview);
        logoInput.addEventListener('change', updateLogoPreview);
        logoPreview.addEventListener('error', () => {
            if (logoPreview.src !== new URL(logoFallback, window.location.href).href) {
                logoPreview.src = logoFallback;
            }
        });
    }

    const logoFileInput = page.querySelector('[data-logo-file-input]');
    const logoDropzone = page.querySelector('[data-logo-dropzone]');

    if (logoFileInput && logoPreview) {
        logoFileInput.addEventListener('change', () => {
            const file = logoFileInput.files?.[0];
            if (!file) return;

            if (file.type.startsWith('image/') || /\.(jpe?g|png|webp)$/i.test(file.name)) {
                const reader = new FileReader();
                reader.onload = (e) => {
                    logoPreview.src = e.target.result;
                    syncDirtyState();
                };
                reader.readAsDataURL(file);
            }
        });
    }

    if (logoDropzone && logoFileInput) {
        ['dragenter', 'dragover'].forEach((eventName) => {
            logoDropzone.addEventListener(eventName, (e) => {
                e.preventDefault();
                e.stopPropagation();
                logoDropzone.classList.add('is-dragover');
            });
        });

        ['dragleave', 'drop'].forEach((eventName) => {
            logoDropzone.addEventListener(eventName, (e) => {
                e.preventDefault();
                e.stopPropagation();
                logoDropzone.classList.remove('is-dragover');
            });
        });

        logoDropzone.addEventListener('drop', (e) => {
            const files = e.dataTransfer?.files;
            if (files && files.length > 0) {
                logoFileInput.files = files;
                logoFileInput.dispatchEvent(new Event('change', { bubbles: true }));
            }
        });
    }

    const form = page.querySelector('[data-admin-settings-form]');
    const submitButton = form?.querySelector('[data-settings-submit]');
    const resetButton = form?.querySelector('[data-settings-reset]');
    const changeStatus = form?.querySelector('[data-settings-change-status]');
    const changeStatusText = changeStatus?.querySelector('p');
    if (!form || !submitButton) return;

    function normalizeControl(control) {
        if (control.type === 'checkbox' || control.type === 'radio') return control.checked;
        return typeof control.value === 'string' ? control.value.trim() : control.value;
    }

    function getFormState() {
        return JSON.stringify(Array.from(form.elements)
            .filter((control) => control.name && !control.disabled
                && !['submit', 'reset', 'button'].includes(control.type))
            .map((control) => [control.name, normalizeControl(control)]));
    }

    const initialState = getFormState();

    function syncDirtyState() {
        const isDirty = getFormState() !== initialState;
        submitButton.disabled = !isDirty;
        if (resetButton) resetButton.disabled = !isDirty;
        if (changeStatus) changeStatus.classList.toggle('is-dirty', isDirty);
        if (changeStatusText) {
            changeStatusText.textContent = isDirty
                ? 'لديك تغييرات غير محفوظة'
                : 'لا توجد تغييرات غير محفوظة';
        }
    }

    form.addEventListener('input', syncDirtyState);
    form.addEventListener('change', syncDirtyState);
    form.addEventListener('reset', () => {
        window.setTimeout(() => {
            updateLogoPreview();
            syncDirtyState();
        }, 0);
    });
    form.addEventListener('submit', () => {
        submitButton.disabled = true;
        submitButton.setAttribute('aria-busy', 'true');
    });

    // ==========================================================================
    // Hero Slides Live Previews & Color Handlers
    // ==========================================================================
    page.querySelectorAll('[data-slide-file-input]').forEach((fileInput) => {
        const index = fileInput.dataset.slideFileInput;
        const previewImg = page.querySelector(`[data-slide-preview="${index}"]`);
        if (!previewImg) return;

        fileInput.addEventListener('change', () => {
            const file = fileInput.files?.[0];
            if (!file) return;

            if (file.type.startsWith('image/') || /\.(jpe?g|png|webp)$/i.test(file.name)) {
                const reader = new FileReader();
                reader.onload = (e) => {
                    previewImg.src = e.target.result;
                    syncDirtyState();
                };
                reader.readAsDataURL(file);
            }
        });
    });

    page.querySelectorAll('[data-color-picker]').forEach((colorPicker) => {
        const index = colorPicker.dataset.colorPicker;
        const colorInput = page.querySelector(`[data-color-input="${index}"]`);
        const miniAccent = page.querySelector(`[data-mini-title-accent="${index}"]`);

        colorPicker.addEventListener('input', () => {
            if (colorInput) {
                colorInput.value = colorPicker.value;
                if (miniAccent) miniAccent.style.color = colorPicker.value;
                syncDirtyState();
            }
        });
    });

    page.querySelectorAll('[data-color-presets]').forEach((presetContainer) => {
        const index = presetContainer.dataset.colorPresets;
        const colorPicker = page.querySelector(`[data-color-picker="${index}"]`);
        const colorInput = page.querySelector(`[data-color-input="${index}"]`);
        const miniAccent = page.querySelector(`[data-mini-title-accent="${index}"]`);

        presetContainer.querySelectorAll('[data-set-color]').forEach((btn) => {
            btn.addEventListener('click', () => {
                const color = btn.dataset.setColor;
                if (colorPicker) colorPicker.value = color;
                if (colorInput) colorInput.value = color;
                if (miniAccent) miniAccent.style.color = color;
                syncDirtyState();
            });
        });
    });

    // Real-time Card Title & Mini-Preview Text Sync
    page.querySelectorAll('[data-slide-input-title-white]').forEach((input) => {
        const index = input.dataset.slideInputTitleWhite;
        const headerTitle = page.querySelector(`[data-slide-header-title="${index}"]`);
        const miniTitle = page.querySelector(`[data-mini-title-white="${index}"]`);

        input.addEventListener('input', () => {
            const val = input.value.trim();
            const fallback = `شريحة العرض ${parseInt(index, 10) + 1}`;
            if (headerTitle) headerTitle.textContent = val || fallback;
            if (miniTitle) miniTitle.textContent = val || 'عنوان الشريحة';
        });
    });

    page.querySelectorAll('[data-slide-input-title-accent]').forEach((input) => {
        const index = input.dataset.slideInputTitleAccent;
        const miniAccent = page.querySelector(`[data-mini-title-accent="${index}"]`);

        input.addEventListener('input', () => {
            if (miniAccent) miniAccent.textContent = input.value.trim();
        });
    });

    page.querySelectorAll('[data-slide-input-pill]').forEach((input) => {
        const index = input.dataset.slideInputPill;
        const miniPill = page.querySelector(`[data-mini-pill-text="${index}"]`);

        input.addEventListener('input', () => {
            if (miniPill) miniPill.textContent = input.value.trim() || 'متجر الأمواج';
        });
    });

    page.querySelectorAll('[data-slide-select-pulse]').forEach((select) => {
        const index = select.dataset.slideSelectPulse;
        const miniDot = page.querySelector(`[data-mini-pulse="${index}"]`);

        select.addEventListener('change', () => {
            if (miniDot) {
                miniDot.className = `hero-slide-card__mini-dot ${select.value}`;
            }
        });
    });

    page.querySelectorAll('[data-slide-toggle]').forEach((checkbox) => {
        const index = checkbox.dataset.slideToggle;
        const badge = page.querySelector(`[data-slide-status-badge="${index}"]`);

        checkbox.addEventListener('change', () => {
            if (badge) {
                badge.textContent = checkbox.checked ? 'نشطة ومفعّلة' : 'معطلة مؤقتاً';
                badge.classList.toggle('is-active', checkbox.checked);
                badge.classList.toggle('is-inactive', !checkbox.checked);
            }
        });
    });

    syncDirtyState();
}());
