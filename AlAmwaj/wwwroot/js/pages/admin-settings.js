/**
 * Admin Settings Page Scripts — Al-Amwaj (محلات الأمواج)
 * Vanilla JS tab switching, live logo preview, and dirty state tracking.
 */
(function () {
    'use strict';

    // -------------------------------------------------------------------------
    // 1. Tab Navigation
    // -------------------------------------------------------------------------
    const tabs = document.querySelectorAll('[data-settings-tab]');
    const panels = document.querySelectorAll('[data-settings-panel]');

    function switchTab(targetId) {
        tabs.forEach((tab) => {
            const isMatch = tab.getAttribute('data-settings-tab') === targetId;
            tab.setAttribute('aria-selected', isMatch ? 'true' : 'false');
            tab.classList.toggle('is-active', isMatch);
        });

        panels.forEach((panel) => {
            const isMatch = panel.getAttribute('data-settings-panel') === targetId;
            if (isMatch) {
                panel.removeAttribute('hidden');
            } else {
                panel.setAttribute('hidden', '');
            }
        });
    }

    tabs.forEach((tab) => {
        tab.addEventListener('click', () => {
            const targetId = tab.getAttribute('data-settings-tab');
            if (targetId) {
                switchTab(targetId);
            }
        });
    });

    // -------------------------------------------------------------------------
    // 2. Logo Preview
    // -------------------------------------------------------------------------
    const logoInput = document.querySelector('[data-logo-input]');
    const logoPreview = document.querySelector('[data-logo-preview]');
    const defaultLogoUrl = '/images/al-amwaj-logo.webp';

    function updateLogoPreview() {
        if (!logoPreview) return;
        const val = logoInput?.value?.trim();
        logoPreview.src = val || defaultLogoUrl;
    }

    if (logoInput && logoPreview) {
        logoInput.addEventListener('input', updateLogoPreview);
        logoInput.addEventListener('change', updateLogoPreview);
    }

    // -------------------------------------------------------------------------
    // 3. Form Dirty State & Submit Activation
    // -------------------------------------------------------------------------
    const form = document.querySelector('[data-admin-settings-form]');
    const submitBtn = form?.querySelector('[data-settings-submit]');

    if (!form || !submitBtn) return;

    function getFormState() {
        return Array.from(form.elements)
            .filter((el) => {
                if (!el.name || el.disabled) return false;
                if (['submit', 'reset', 'button'].includes(el.type)) return false;
                return true;
            })
            .map((el) => [el.name, el.type === 'checkbox' ? el.checked : el.value.trim()])
            .map(([k, v]) => `${k}=${v}`)
            .join('&');
    }

    const initialState = getFormState();

    function syncDirtyState() {
        const currentState = getFormState();
        const isDirty = currentState !== initialState;
        const isValid = form.checkValidity();
        submitBtn.disabled = !isDirty || !isValid;
    }

    form.addEventListener('input', syncDirtyState);
    form.addEventListener('change', syncDirtyState);

    form.addEventListener('reset', () => {
        window.setTimeout(() => {
            updateLogoPreview();
            syncDirtyState();
        }, 0);
    });

    // Initial check
    syncDirtyState();
})();
