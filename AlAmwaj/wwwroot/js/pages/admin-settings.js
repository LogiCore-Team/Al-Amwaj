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

    syncDirtyState();
}());
