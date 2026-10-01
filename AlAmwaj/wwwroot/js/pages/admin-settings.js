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
    // Visual Live Hero Slides WYSIWYG Editor
    // ==========================================================================
    const heroEditor = page.querySelector('[data-hero-live-editor]');
    if (heroEditor) {
        let activeSlideIndex = 0;
        const slideFilePreviews = [null, null, null];

        const tabButtons = Array.from(heroEditor.querySelectorAll('[data-hero-tab]'));
        const statusPill = heroEditor.querySelector('[data-hero-status-pill]');
        const activeToggle = heroEditor.querySelector('[data-hero-active-toggle]');
        const uploadTrigger = heroEditor.querySelector('[data-hero-upload-trigger]');
        const bgImg = heroEditor.querySelector('[data-hero-bg-img]');
        const pulseDot = heroEditor.querySelector('[data-hero-pulse-dot]');
        const pulseSelect = heroEditor.querySelector('[data-hero-pulse-select]');
        const colorPicker = heroEditor.querySelector('[data-hero-color-picker]');
        const quickColorBtns = Array.from(heroEditor.querySelectorAll('[data-hero-quick-color]'));
        const editableElements = Array.from(heroEditor.querySelectorAll('[data-hero-bind]'));
        const linkInput = heroEditor.querySelector('[data-hero-bind-input="CtaHref"]');

        function getHiddenInput(index, fieldName) {
            return page.querySelector(`[data-hero-hidden-inputs] input[data-slide-field="${index}"][data-name="${fieldName}"]`);
        }

        function getFileInput(index) {
            return document.getElementById(`hero-slide-file-${index}`);
        }

        function loadSlide(index) {
            activeSlideIndex = index;

            // 1. Update Tabs
            tabButtons.forEach((btn) => {
                const isSelected = btn.dataset.heroTab === String(index);
                btn.classList.toggle('is-active', isSelected);
                btn.setAttribute('aria-selected', isSelected ? 'true' : 'false');
            });

            // 2. Active Toggle & Status Pill
            const isActive = getHiddenInput(index, 'IsActive')?.value === 'true';
            if (activeToggle) activeToggle.checked = isActive;
            if (statusPill) {
                statusPill.textContent = isActive ? 'نشطة ومفعّلة' : 'معطلة مؤقتاً';
                statusPill.classList.toggle('is-active', isActive);
                statusPill.classList.toggle('is-inactive', !isActive);
            }

            // 3. Background Image
            if (bgImg) {
                if (slideFilePreviews[index]) {
                    bgImg.src = slideFilePreviews[index];
                } else {
                    const savedImg = getHiddenInput(index, 'ImageUrl')?.value;
                    const fallback = `/images/hero-banner${index === 0 ? '' : `-${index + 1}`}.webp`;
                    bgImg.src = savedImg || fallback;
                }
            }

            // 4. Pulse Dot & Select
            const pulseColor = getHiddenInput(index, 'PillPulseColor')?.value || 'bg-emerald-400';
            if (pulseSelect) pulseSelect.value = pulseColor;
            if (pulseDot) pulseDot.className = `hero-live-dot ${pulseColor} animate-pulse`;

            // 5. Accent Title Color & Swatch
            const accentColor = getHiddenInput(index, 'TitleAccentColor')?.value || '#38BDF8';
            if (colorPicker) colorPicker.value = accentColor;
            const titleAccentEl = heroEditor.querySelector('[data-hero-bind="TitleAccent"]');
            if (titleAccentEl) titleAccentEl.style.color = accentColor;

            // 6. Content-Editable Text Elements
            editableElements.forEach((el) => {
                const fieldName = el.dataset.heroBind;
                const hiddenVal = getHiddenInput(index, fieldName)?.value;
                el.textContent = hiddenVal !== undefined && hiddenVal !== null ? hiddenVal : '';
            });

            // 7. CTA Link Input
            if (linkInput) {
                linkInput.value = getHiddenInput(index, 'CtaHref')?.value || '/Products';
            }
        }

        // Apply accent color helper
        function applyAccentColor(color) {
            if (!color) return;
            const titleAccentEl = heroEditor.querySelector('[data-hero-bind="TitleAccent"]');
            if (titleAccentEl) titleAccentEl.style.color = color;
            if (colorPicker) colorPicker.value = color;

            const hidden = getHiddenInput(activeSlideIndex, 'TitleAccentColor');
            if (hidden) {
                hidden.value = color;
                syncDirtyState();
            }
        }

        // Tab Switching
        tabButtons.forEach((btn) => {
            btn.addEventListener('click', () => {
                const targetIdx = parseInt(btn.dataset.heroTab, 10);
                if (!isNaN(targetIdx) && targetIdx !== activeSlideIndex) {
                    loadSlide(targetIdx);
                }
            });
        });

        // Active Toggle
        if (activeToggle) {
            activeToggle.addEventListener('change', () => {
                const isChecked = activeToggle.checked;
                if (statusPill) {
                    statusPill.textContent = isChecked ? 'نشطة ومفعّلة' : 'معطلة مؤقتاً';
                    statusPill.classList.toggle('is-active', isChecked);
                    statusPill.classList.toggle('is-inactive', !isChecked);
                }
                const hidden = getHiddenInput(activeSlideIndex, 'IsActive');
                if (hidden) {
                    hidden.value = isChecked ? 'true' : 'false';
                    syncDirtyState();
                }
            });
        }

        // Upload Trigger & Drag-and-Drop on Canvas
        if (uploadTrigger) {
            uploadTrigger.addEventListener('click', (e) => {
                e.preventDefault();
                getFileInput(activeSlideIndex)?.click();
            });
        }

        const heroCanvas = heroEditor.querySelector('[data-hero-canvas]');
        if (heroCanvas) {
            ['dragenter', 'dragover'].forEach((eventName) => {
                heroCanvas.addEventListener(eventName, (e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    heroCanvas.classList.add('is-dragover');
                });
            });

            ['dragleave', 'drop'].forEach((eventName) => {
                heroCanvas.addEventListener(eventName, (e) => {
                    e.preventDefault();
                    e.stopPropagation();
                    heroCanvas.classList.remove('is-dragover');
                });
            });

            heroCanvas.addEventListener('drop', (e) => {
                const files = e.dataTransfer?.files;
                if (files && files.length > 0) {
                    const file = files[0];
                    if (file.type.startsWith('image/') || /\.(jpe?g|png|webp)$/i.test(file.name)) {
                        const fileInput = getFileInput(activeSlideIndex);
                        if (fileInput) {
                            try {
                                const dt = new DataTransfer();
                                dt.items.add(file);
                                fileInput.files = dt.files;
                                fileInput.dispatchEvent(new Event('change', { bubbles: true }));
                            } catch (_) {
                                const reader = new FileReader();
                                reader.onload = (ev) => {
                                    slideFilePreviews[activeSlideIndex] = ev.target.result;
                                    if (bgImg) bgImg.src = ev.target.result;
                                    syncDirtyState();
                                };
                                reader.readAsDataURL(file);
                            }
                        }
                    }
                }
            });
        }

        // File Inputs Listener
        for (let i = 0; i < 3; i++) {
            const fileInput = getFileInput(i);
            if (!fileInput) continue;

            fileInput.addEventListener('change', () => {
                const file = fileInput.files?.[0];
                if (!file) return;

                if (file.type.startsWith('image/') || /\.(jpe?g|png|webp)$/i.test(file.name)) {
                    const reader = new FileReader();
                    reader.onload = (e) => {
                        slideFilePreviews[i] = e.target.result;
                        if (activeSlideIndex === i && bgImg) {
                            bgImg.src = e.target.result;
                        }
                        syncDirtyState();
                    };
                    reader.readAsDataURL(file);
                }
            });
        }

        // Pulse Color Select
        if (pulseSelect) {
            pulseSelect.addEventListener('change', () => {
                const colorClass = pulseSelect.value;
                if (pulseDot) pulseDot.className = `hero-live-dot ${colorClass} animate-pulse`;
                const hidden = getHiddenInput(activeSlideIndex, 'PillPulseColor');
                if (hidden) {
                    hidden.value = colorClass;
                    syncDirtyState();
                }
            });
        }

        // Accent Color Swatch & Preset Buttons
        if (colorPicker) {
            colorPicker.addEventListener('input', () => applyAccentColor(colorPicker.value));
        }
        quickColorBtns.forEach((btn) => {
            btn.addEventListener('click', () => applyAccentColor(btn.dataset.heroQuickColor));
        });

        // Editable Text Fields Bindings
        const fallbackPlaceholders = {
            PillText: 'متجر الأمواج',
            TitleWhite: 'عنوان الشريحة',
            TitleAccent: '',
            Description: '',
            CtaText: 'استكشف المنتجات'
        };

        editableElements.forEach((el) => {
            const fieldName = el.dataset.heroBind;

            // On typing: sync immediately to hidden input
            el.addEventListener('input', () => {
                const hidden = getHiddenInput(activeSlideIndex, fieldName);
                if (hidden) {
                    hidden.value = el.innerText.trim();
                    syncDirtyState();
                }
            });

            // Single line prevention of Enter key
            if (['PillText', 'TitleWhite', 'TitleAccent', 'CtaText'].includes(fieldName)) {
                el.addEventListener('keydown', (e) => {
                    if (e.key === 'Enter') {
                        e.preventDefault();
                        el.blur();
                    }
                });
            }

            // Clean paste as plain text
            el.addEventListener('paste', (e) => {
                e.preventDefault();
                const text = (e.clipboardData || window.clipboardData).getData('text/plain');
                document.execCommand('insertText', false, text);
            });

            // Handle blur fallback if empty
            el.addEventListener('blur', () => {
                if (!el.innerText.trim() && fallbackPlaceholders[fieldName]) {
                    el.textContent = fallbackPlaceholders[fieldName];
                    const hidden = getHiddenInput(activeSlideIndex, fieldName);
                    if (hidden) {
                        hidden.value = el.textContent;
                        syncDirtyState();
                    }
                }
            });
        });

        // CTA Href Link Input
        if (linkInput) {
            linkInput.addEventListener('input', () => {
                const hidden = getHiddenInput(activeSlideIndex, 'CtaHref');
                if (hidden) {
                    hidden.value = linkInput.value.trim();
                    syncDirtyState();
                }
            });
        }

        // Initialize Slide 0
        loadSlide(0);

        // Reset Listener
        form.addEventListener('reset', () => {
            window.setTimeout(() => {
                for (let i = 0; i < 3; i++) slideFilePreviews[i] = null;
                loadSlide(activeSlideIndex);
            }, 0);
        });
    }

    syncDirtyState();
}());
