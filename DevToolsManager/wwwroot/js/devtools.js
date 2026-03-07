let dashboardChart = null;
let dashboardData = null;
let dashboardSummary = null;
let confirmModalTrigger = null;
let confirmModalCloseTimer = 0;

document.addEventListener('DOMContentLoaded', () => {
    initThemeToggle();
    initAccentSelector();
    initDensity();
    initMotion();
    initSettingsDrawer();
    initAccentSwatches();
    initSidebar();
    initSearch();
    initBulkSelect();
    initAutoSubmitControls();
    initImageUpload();
    initNewCategory();
    initConfirmModal();
    initActionDelegation();
    initDashboardWorkspace();
    initToastsFromServer();
    initCountUpAnimations();
    initKeyboardShortcuts();
});

function debounce(fn, delay) {
    let timer = 0;
    return (...args) => {
        window.clearTimeout(timer);
        timer = window.setTimeout(() => fn(...args), delay);
    };
}

function getAntiForgeryToken() {
    const meta = document.querySelector('meta[name="csrf-token"]');
    if (meta instanceof HTMLMetaElement && meta.content) {
        return meta.content;
    }

    const el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
}

function getConfirmModal() {
    return document.getElementById('confirmModal');
}

function getConfirmModalPanel() {
    return document.querySelector('#confirmModal .dt-modal-panel');
}

function isConfirmModalOpen() {
    const modal = getConfirmModal();
    return !!modal && !modal.hidden;
}

function openConfirmModal(trigger = null) {
    const modal = getConfirmModal();
    if (!modal) {
        return;
    }

    window.clearTimeout(confirmModalCloseTimer);
    confirmModalTrigger = trigger instanceof HTMLElement
        ? trigger
        : (document.activeElement instanceof HTMLElement ? document.activeElement : null);

    modal.hidden = false;
    modal.setAttribute('aria-hidden', 'false');
    document.body.classList.add('dt-modal-open');

    window.requestAnimationFrame(() => {
        modal.classList.add('is-open');
        const focusTarget = modal.querySelector('[data-modal-close]');
        if (focusTarget instanceof HTMLButtonElement) {
            focusTarget.focus();
        } else {
            getConfirmModalPanel()?.focus();
        }
    });
}

function closeConfirmModal(restoreFocus = true) {
    const modal = getConfirmModal();
    if (!modal) {
        return;
    }

    modal.classList.remove('is-open');
    modal.setAttribute('aria-hidden', 'true');
    document.body.classList.remove('dt-modal-open');
    window.clearTimeout(confirmModalCloseTimer);
    confirmModalCloseTimer = window.setTimeout(() => {
        modal.hidden = true;
        resetConfirmModalForm();
    }, 180);

    if (restoreFocus && confirmModalTrigger) {
        confirmModalTrigger.focus();
    }

    confirmModalTrigger = null;
}

function resetConfirmModalForm() {
    const form = document.getElementById('confirmModal-form');
    if (!form) {
        return;
    }

    form.method = 'post';
    form.action = '';
    delete form.dataset.requestMethod;
    form.querySelectorAll('.bulk-id-input').forEach((input) => input.remove());

    const buttonText = document.getElementById('confirmModal-buttonText');
    if (buttonText) {
        buttonText.textContent = 'Confirm';
    }

    const title = document.getElementById('confirmModalLabel');
    if (title) {
        title.textContent = 'Confirm action';
    }

    const message = document.getElementById('confirmModal-message');
    if (message) {
        message.textContent = 'Please confirm this action.';
    }
}

function setModalContent(titleText, messageText, buttonTextValue) {
    const title = document.getElementById('confirmModalLabel');
    const message = document.getElementById('confirmModal-message');
    const buttonText = document.getElementById('confirmModal-buttonText');

    if (title) {
        title.textContent = titleText;
    }

    if (message) {
        message.textContent = messageText;
    }

    if (buttonText) {
        buttonText.textContent = buttonTextValue;
    }
}

function trapModalFocus(event, modalElement) {
    if (event.key !== 'Tab' || !isConfirmModalOpen()) {
        return;
    }

    const focusableElements = Array.from(modalElement.querySelectorAll('button, [href], input, select, textarea, [tabindex]:not([tabindex="-1"])'))
        .filter((element) => element instanceof HTMLElement && !element.hidden && !element.hasAttribute('disabled'));

    if (focusableElements.length === 0) {
        return;
    }

    const first = focusableElements[0];
    const last = focusableElements[focusableElements.length - 1];
    const active = document.activeElement;

    if (event.shiftKey && active === first) {
        event.preventDefault();
        last.focus();
        return;
    }

    if (!event.shiftKey && active === last) {
        event.preventDefault();
        first.focus();
    }
}

function showToast(message, type = 'info') {
    const container = document.getElementById('toast-container');
    if (!container) {
        return;
    }

    const icons = {
        success: 'fa-check-circle',
        error: 'fa-triangle-exclamation',
        warning: 'fa-circle-exclamation',
        info: 'fa-circle-info'
    };

    const toast = document.createElement('div');
    toast.className = `dt-toast dt-toast-${type}`;

    const icon = document.createElement('i');
    icon.className = `fas ${icons[type] || icons.info}`;

    const text = document.createElement('span');
    text.textContent = message;

    const closeButton = document.createElement('button');
    closeButton.type = 'button';
    closeButton.setAttribute('aria-label', 'Close notification');
    closeButton.textContent = '×';
    closeButton.addEventListener('click', () => toast.remove());

    toast.append(icon, text, closeButton);
    container.appendChild(toast);

    const duration = type === 'error' ? 5200 : 3600;
    window.setTimeout(() => toast.classList.add('fade-out'), duration - 260);
    window.setTimeout(() => toast.remove(), duration);
}

const accentOptions = new Set(['blue', 'green', 'purple', 'pink', 'orange']);

function applyTheme(theme, persist = true) {
    document.documentElement.setAttribute('data-theme', theme);
    document.documentElement.style.colorScheme = theme;

    const computed = getComputedStyle(document.documentElement);
    const themeColor = computed.getPropertyValue('--bg-canvas').trim();
    const themeMeta = document.querySelector('meta[name="theme-color"]');
    if (themeMeta && themeColor) {
        themeMeta.setAttribute('content', themeColor);
    }

    document.querySelectorAll('[data-theme-label]').forEach((label) => {
        label.textContent = theme === 'dark' ? 'Dark theme' : 'Light theme';
    });

    document.querySelectorAll('[data-theme-toggle]').forEach((button) => {
        button.setAttribute('aria-pressed', String(theme === 'dark'));
        const icon = button.querySelector('i');
        if (icon) {
            icon.className = theme === 'dark' ? 'fas fa-moon' : 'fas fa-sun';
        }
    });

    if (persist) {
        window.localStorage.setItem('dt-theme', theme);
    }

    document.dispatchEvent(new CustomEvent('dt-themechange', { detail: { theme } }));
}

function applyAccent(accent, persist = true) {
    const normalizedAccent = accentOptions.has(accent) ? accent : 'blue';
    document.documentElement.setAttribute('data-accent', normalizedAccent);

    document.querySelectorAll('[data-accent-select]').forEach((select) => {
        if (select instanceof HTMLSelectElement) {
            select.value = normalizedAccent;
        }
    });

    if (persist) {
        window.localStorage.setItem('dt-accent', normalizedAccent);
    }

    document.dispatchEvent(new CustomEvent('dt-accentchange', { detail: { accent: normalizedAccent } }));
}

function initThemeToggle() {
    const toggles = document.querySelectorAll('[data-theme-toggle]');
    if (toggles.length === 0) {
        return;
    }

    const saved = window.localStorage.getItem('dt-theme');
    const initialTheme = saved || document.documentElement.getAttribute('data-theme') || 'light';
    applyTheme(initialTheme, false);

    toggles.forEach((button) => {
        button.addEventListener('click', () => {
            const currentTheme = document.documentElement.getAttribute('data-theme') || 'light';
            applyTheme(currentTheme === 'dark' ? 'light' : 'dark');
        });
    });
}

function initAccentSelector() {
    const selectors = document.querySelectorAll('[data-accent-select]');
    if (selectors.length === 0) {
        return;
    }

    const savedAccent = window.localStorage.getItem('dt-accent') || document.documentElement.getAttribute('data-accent') || 'blue';
    applyAccent(savedAccent, false);

    selectors.forEach((select) => {
        if (select instanceof HTMLSelectElement) {
            select.addEventListener('change', () => applyAccent(select.value));
        }
    });
}

function applyDensity(density, persist = true) {
    const d = density === 'compact' ? 'compact' : 'comfortable';
    document.documentElement.setAttribute('data-density', d);

    document.querySelectorAll('[data-density-option]').forEach((btn) => {
        btn.setAttribute('aria-pressed', String(btn.dataset.densityOption === d));
    });

    if (persist) {
        window.localStorage.setItem('dt-density', d);
    }
}

function initDensity() {
    const saved = window.localStorage.getItem('dt-density') || 'comfortable';
    applyDensity(saved, false);

    document.querySelectorAll('[data-density-option]').forEach((btn) => {
        btn.addEventListener('click', () => applyDensity(btn.dataset.densityOption ?? 'comfortable'));
    });
}

function applyMotion(mode, persist = true) {
    const normalized = mode === 'quiet' ? 'quiet' : 'standard';
    document.documentElement.setAttribute('data-motion', normalized);

    document.querySelectorAll('[data-motion-option]').forEach((btn) => {
        btn.setAttribute('aria-pressed', String(btn.dataset.motionOption === normalized));
    });

    if (persist) {
        window.localStorage.setItem('dt-motion', normalized);
    }

    document.dispatchEvent(new CustomEvent('dt-motionchange', { detail: { motion: normalized } }));
}

function initMotion() {
    const saved = window.localStorage.getItem('dt-motion') || document.documentElement.getAttribute('data-motion') || 'standard';
    applyMotion(saved, false);

    document.querySelectorAll('[data-motion-option]').forEach((btn) => {
        btn.addEventListener('click', () => applyMotion(btn.dataset.motionOption ?? 'standard'));
    });
}

function initAccentSwatches() {
    const swatches = document.querySelectorAll('[data-accent-swatch]');
    if (swatches.length === 0) {
        return;
    }

    const currentAccent = document.documentElement.getAttribute('data-accent') || 'blue';
    swatches.forEach((swatch) => {
        swatch.classList.toggle('is-active', swatch.dataset.accentSwatch === currentAccent);
    });

    swatches.forEach((swatch) => {
        swatch.addEventListener('click', () => applyAccent(swatch.dataset.accentSwatch ?? 'blue'));
    });

    document.addEventListener('dt-accentchange', (e) => {
        const accent = e instanceof CustomEvent ? e.detail?.accent : '';
        swatches.forEach((s) => {
            s.classList.toggle('is-active', s.dataset.accentSwatch === accent);
        });
    });
}

function initSettingsDrawer() {
    const trigger = document.getElementById('settingsTrigger');
    const panel = document.getElementById('settingsPanel');
    const closeBtn = document.getElementById('settingsClose');
    if (!trigger || !panel) {
        return;
    }

    function openDrawer() {
        panel.classList.add('is-open');
        panel.setAttribute('aria-hidden', 'false');
        trigger.setAttribute('aria-expanded', 'true');
        trigger.classList.add('is-active');
        (closeBtn instanceof HTMLButtonElement ? closeBtn : panel.querySelector('button, [href], input, select'))?.focus();
    }

    function closeDrawer() {
        panel.classList.remove('is-open');
        panel.setAttribute('aria-hidden', 'true');
        trigger.setAttribute('aria-expanded', 'false');
        trigger.classList.remove('is-active');
    }

    trigger.addEventListener('click', (e) => {
        e.stopPropagation();
        panel.classList.contains('is-open') ? closeDrawer() : openDrawer();
    });

    if (closeBtn) {
        closeBtn.addEventListener('click', closeDrawer);
    }

    document.addEventListener('click', (e) => {
        if (!panel.contains(e.target) && e.target !== trigger) {
            closeDrawer();
        }
    });

    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape' && panel.classList.contains('is-open')) {
            closeDrawer();
            trigger.focus();
        }

        if ((e.ctrlKey || e.metaKey) && e.key === '.') {
            e.preventDefault();
            panel.classList.contains('is-open') ? closeDrawer() : openDrawer();
        }
    });
}

function initSidebar() {
    const toggle = document.getElementById('sidebarToggle');
    const sidebar = document.getElementById('sidebar');
    const overlay = document.getElementById('sidebarOverlay');
    if (!toggle || !sidebar || !overlay) {
        return;
    }

    const closeSidebar = () => {
        sidebar.classList.remove('show');
        overlay.classList.remove('show');
        toggle.setAttribute('aria-expanded', 'false');
    };

    const openSidebar = () => {
        sidebar.classList.add('show');
        overlay.classList.add('show');
        toggle.setAttribute('aria-expanded', 'true');
    };

    toggle.addEventListener('click', () => {
        if (sidebar.classList.contains('show')) {
            closeSidebar();
        } else {
            openSidebar();
        }
    });

    overlay.addEventListener('click', closeSidebar);

    document.querySelectorAll('.dt-nav-link').forEach((link) => {
        link.addEventListener('click', () => {
            if (window.innerWidth <= 960) {
                closeSidebar();
            }
        });
    });

    window.addEventListener('resize', () => {
        if (window.innerWidth > 960) {
            closeSidebar();
        }
    });
}

function syncHistoryDates() {
    const stream = document.querySelector('.dt-history-stream');
    if (!stream) {
        return;
    }

    const children = Array.from(stream.children);
    let currentDate = null;
    let items = [];

    const flushGroup = () => {
        if (!currentDate) {
            return;
        }
        currentDate.hidden = items.length > 0 && items.every((item) => item.hidden);
    };

    children.forEach((child) => {
        if (child.classList.contains('dt-history-date')) {
            flushGroup();
            currentDate = child;
            items = [];
            return;
        }

        if (child.classList.contains('dt-history-item')) {
            items.push(child);
        }
    });

    flushGroup();
}

function filterSearchTargets(termValue = null) {
    const searchInput = document.getElementById('globalSearch');
    if (!searchInput) {
        return;
    }

    const term = (typeof termValue === 'string' ? termValue : searchInput.value).toLowerCase().trim();
    const targets = document.querySelectorAll('[data-search-terms]');
    let visibleCount = 0;

    targets.forEach((target) => {
        const haystack = (target.dataset.searchTerms || '').toLowerCase();
        const match = !term || haystack.includes(term);
        target.hidden = !match;
        if (match) {
            visibleCount += 1;
        }
    });

    const emptyState = document.getElementById('emptySearchState');
    if (emptyState) {
        emptyState.hidden = !(term && visibleCount === 0);
    }

    syncHistoryDates();
    updateSelectedCount();
}

function initSearch() {
    const searchInput = document.getElementById('globalSearch');
    if (!searchInput) {
        return;
    }

    searchInput.addEventListener('input', debounce(() => filterSearchTargets(searchInput.value), 120));
}

function initBulkSelect() {
    const selectAll = document.getElementById('selectAll');
    if (!selectAll) {
        return;
    }

    selectAll.addEventListener('change', () => {
        const rows = document.querySelectorAll('.row-checkbox');
        rows.forEach((checkbox) => {
            const row = checkbox.closest('tr');
            if (!row || row.hidden) {
                return;
            }
            checkbox.checked = selectAll.checked;
        });
        updateSelectedCount();
    });

    document.addEventListener('change', (event) => {
        const target = event.target;
        if (target instanceof HTMLInputElement && target.classList.contains('row-checkbox')) {
            updateSelectedCount();
        }
    });
}

function flashElement(element) {
    if (!(element instanceof HTMLElement)) {
        return;
    }

    element.classList.remove('is-flash');
    void element.offsetWidth;
    element.classList.add('is-flash');
}

function setButtonBusy(button, isBusy) {
    if (!(button instanceof HTMLButtonElement)) {
        return;
    }

    button.disabled = isBusy;
    button.classList.toggle('is-busy', isBusy);
    button.setAttribute('aria-busy', String(isBusy));
}

function updateSelectedCount() {
    const checked = document.querySelectorAll('.row-checkbox:checked');
    const countEl = document.getElementById('selectedCount');
    const deleteBtn = document.getElementById('bulkDeleteBtn');
    const selectAll = document.getElementById('selectAll');
    const visibleCheckboxes = Array.from(document.querySelectorAll('.row-checkbox')).filter((checkbox) => !checkbox.closest('tr')?.hidden);
    const visibleChecked = visibleCheckboxes.filter((checkbox) => checkbox.checked);

    document.querySelectorAll('.row-checkbox').forEach((checkbox) => {
        checkbox.closest('tr')?.classList.toggle('is-selected', checkbox.checked);
    });

    if (countEl) {
        countEl.textContent = checked.length > 0
            ? `${checked.length} selected${visibleChecked.length > 0 ? ` · ${visibleChecked.length} visible` : ''}`
            : '0 selected';
        countEl.classList.toggle('visible', checked.length > 0);
        flashElement(countEl);
    }

    if (deleteBtn) {
        deleteBtn.hidden = checked.length === 0;
    }

    if (selectAll instanceof HTMLInputElement) {
        selectAll.checked = visibleCheckboxes.length > 0 && visibleChecked.length === visibleCheckboxes.length;
        selectAll.indeterminate = visibleChecked.length > 0 && visibleChecked.length < visibleCheckboxes.length;
    }
}

function getSelectedIds() {
    return Array.from(document.querySelectorAll('.row-checkbox:checked')).map((checkbox) => checkbox.value);
}

function applySelectionMode(mode, trigger = null) {
    const allCheckboxes = Array.from(document.querySelectorAll('.row-checkbox'));
    if (allCheckboxes.length === 0) {
        return;
    }

    const visibleCheckboxes = allCheckboxes.filter((checkbox) => !checkbox.closest('tr')?.hidden);
    const matchers = {
        visible: (row) => !!row,
        attention: (row) => row?.dataset.stockState === 'low' || row?.dataset.stockState === 'out',
        priority: (row) => row?.dataset.favorite === 'true'
    };

    if (mode === 'clear') {
        allCheckboxes.forEach((checkbox) => {
            checkbox.checked = false;
        });
        updateSelectedCount();
        showToast('Selection cleared.', 'success');
        return;
    }

    const matcher = matchers[mode];
    if (typeof matcher !== 'function') {
        return;
    }

    const targets = visibleCheckboxes.filter((checkbox) => matcher(checkbox.closest('tr')));
    allCheckboxes.forEach((checkbox) => {
        checkbox.checked = false;
    });

    targets.forEach((checkbox) => {
        checkbox.checked = true;
    });

    updateSelectedCount();

    if (targets.length === 0) {
        const emptyMessage = mode === 'attention'
            ? 'No visible stock alerts to select in this view.'
            : mode === 'priority'
                ? 'No visible favorite products to select in this view.'
                : 'No visible rows to select in this view.';
        showToast(emptyMessage, 'warning');
        return;
    }

    if (trigger instanceof HTMLButtonElement) {
        flashElement(trigger);
    }

    const successMessage = mode === 'attention'
        ? `Selected ${targets.length} stock alert row${targets.length === 1 ? '' : 's'}.`
        : mode === 'priority'
            ? `Selected ${targets.length} favorite row${targets.length === 1 ? '' : 's'}.`
            : `Selected ${targets.length} visible row${targets.length === 1 ? '' : 's'}.`;
    showToast(successMessage, 'success');
}

function copyLicenseKey(licenseId, button) {
    if (!navigator.clipboard?.writeText) {
        showToast('Clipboard access is unavailable in this browser.', 'error');
        return;
    }

    setButtonBusy(button, true);

    fetch(`/licenses/get-key/${licenseId}`, {
        method: 'POST',
        headers: {
            'RequestVerificationToken': getAntiForgeryToken()
        }
    })
        .then((response) => {
            if (!response.ok) {
                throw new Error('Request failed');
            }
            return response.json();
        })
        .then((data) => {
            if (!data.key) {
                throw new Error('Missing license key');
            }
            return navigator.clipboard.writeText(data.key);
        })
        .then(() => {
            if (button) {
                const icon = button.querySelector('i');
                if (icon) {
                    icon.className = 'fas fa-check';
                    window.setTimeout(() => {
                        icon.className = 'fas fa-copy';
                    }, 1400);
                }
            }
            showToast('License key copied.', 'success');
        })
        .catch(() => showToast('Failed to copy the license key.', 'error'))
        .finally(() => {
            setButtonBusy(button, false);
        });
}

function configureModal({ title, message, action, buttonText = 'Confirm', requestMethod = 'post', trigger = null }) {
    const form = document.getElementById('confirmModal-form');
    if (!form) {
        return;
    }

    resetConfirmModalForm();
    setModalContent(title, message, buttonText);
    form.action = action;
    form.dataset.requestMethod = requestMethod.toLowerCase();
    if (requestMethod.toLowerCase() === 'post') {
        form.method = 'post';
    }

    openConfirmModal(trigger);
}

function confirmDelete(url, name, trigger = null) {
    configureModal({
        title: 'Delete item',
        message: `Delete "${name}"? This action cannot be undone.`,
        action: url,
        buttonText: 'Delete',
        requestMethod: 'post',
        trigger
    });
}

function confirmBulkDelete(trigger = null) {
    const ids = getSelectedIds();
    if (ids.length === 0) {
        return;
    }

    configureModal({
        title: 'Delete selected items',
        message: `Delete ${ids.length} selected item${ids.length === 1 ? '' : 's'}? This action cannot be undone.`,
        action: '/inventory/delete-bulk',
        buttonText: 'Delete selected',
        requestMethod: 'post',
        trigger
    });

    const form = document.getElementById('confirmModal-form');
    if (!form) {
        return;
    }

    ids.forEach((id) => {
        const input = document.createElement('input');
        input.type = 'hidden';
        input.name = 'selectedIds';
        input.value = id;
        input.className = 'bulk-id-input';
        form.appendChild(input);
    });
}

function clearHistory(trigger = null) {
    configureModal({
        title: 'Clear history',
        message: 'Clear the activity log for every user? This cannot be undone.',
        action: '/history/clear',
        buttonText: 'Clear history',
        requestMethod: 'post',
        trigger
    });
}

function initConfirmModal() {
    const form = document.getElementById('confirmModal-form');
    const modalElement = getConfirmModal();
    if (!form || !modalElement) {
        return;
    }

    modalElement.addEventListener('click', (event) => {
        const target = event.target;
        if (!(target instanceof HTMLElement)) {
            return;
        }

        if (target.classList.contains('dt-modal') || target.classList.contains('dt-modal-backdrop') || target.closest('[data-modal-close]')) {
            closeConfirmModal();
        }
    });

    modalElement.addEventListener('keydown', (event) => trapModalFocus(event, modalElement));

    form.addEventListener('submit', (event) => {
        const requestMethod = (form.dataset.requestMethod || 'post').toLowerCase();
        if (requestMethod === 'post') {
            return;
        }

        event.preventDefault();

        const submitButton = form.querySelector('button[type="submit"]');
        if (submitButton instanceof HTMLButtonElement) {
            submitButton.disabled = true;
        }

        fetch(form.action, {
            method: requestMethod.toUpperCase()
        })
            .then((response) => {
                if (!response.ok) {
                    throw new Error('Request failed');
                }
                closeConfirmModal(false);
                showToast('History cleared.', 'success');
                window.setTimeout(() => window.location.reload(), 450);
            })
            .catch(() => showToast('Failed to clear history.', 'error'))
            .finally(() => {
                if (submitButton instanceof HTMLButtonElement) {
                    submitButton.disabled = false;
                }
            });
    });
}

function submitForm(form) {
    if (!(form instanceof HTMLFormElement)) {
        return;
    }

    form.classList.add('is-submitting');
    form.setAttribute('aria-busy', 'true');
    form.querySelectorAll('button[type="submit"]').forEach((button) => {
        if (button instanceof HTMLButtonElement) {
            setButtonBusy(button, true);
        }
    });

    if (typeof form.requestSubmit === 'function') {
        form.requestSubmit();
        return;
    }

    form.submit();
}

function initAutoSubmitControls() {
    document.addEventListener('change', (event) => {
        const target = event.target;
        if (!(target instanceof HTMLElement)) {
            return;
        }

        const autoSubmitField = target.closest('[data-auto-submit="true"]');
        if (autoSubmitField instanceof HTMLInputElement || autoSubmitField instanceof HTMLSelectElement) {
            submitForm(autoSubmitField.form);
            return;
        }

        const autoSubmitSelector = target.dataset.autoSubmitForm;
        if (typeof autoSubmitSelector === 'string' && autoSubmitSelector.length > 0) {
            submitForm(document.querySelector(autoSubmitSelector));
        }
    });
}

function initActionDelegation() {
    document.addEventListener('click', (event) => {
        const target = event.target;
        if (!(target instanceof Element)) {
            return;
        }

        const fileTrigger = target.closest('[data-file-trigger]');
        if (fileTrigger instanceof HTMLElement) {
            const selector = fileTrigger.dataset.fileTrigger;
            const input = selector ? document.querySelector(selector) : null;
            if (input instanceof HTMLInputElement) {
                input.click();
            }
            return;
        }

        const stockButton = target.closest('[data-stock-delta]');
        if (stockButton instanceof HTMLButtonElement) {
            const productId = Number.parseInt(stockButton.dataset.productId || stockButton.closest('tr')?.dataset.productId || '', 10);
            const delta = Number.parseInt(stockButton.dataset.stockDelta || '0', 10);
            if (Number.isFinite(productId) && delta !== 0) {
                updateStock(productId, delta, stockButton);
            }
            return;
        }

        const favoriteButton = target.closest('[data-favorite-toggle]');
        if (favoriteButton instanceof HTMLButtonElement) {
            const productId = Number.parseInt(favoriteButton.dataset.productId || favoriteButton.closest('tr')?.dataset.productId || '', 10);
            if (Number.isFinite(productId)) {
                toggleFavorite(productId, favoriteButton);
            }
            return;
        }

        const deleteButton = target.closest('[data-confirm-url]');
        if (deleteButton instanceof HTMLButtonElement) {
            const url = deleteButton.dataset.confirmUrl || '';
            const name = deleteButton.dataset.confirmName || 'this item';
            if (url) {
                confirmDelete(url, name, deleteButton);
            }
            return;
        }

        const bulkDeleteButton = target.closest('[data-bulk-delete]');
        if (bulkDeleteButton instanceof HTMLButtonElement) {
            confirmBulkDelete(bulkDeleteButton);
            return;
        }

        const selectionButton = target.closest('[data-selection-mode]');
        if (selectionButton instanceof HTMLButtonElement) {
            const mode = selectionButton.dataset.selectionMode || '';
            applySelectionMode(mode, selectionButton);
            return;
        }

        const clearHistoryButton = target.closest('[data-clear-history]');
        if (clearHistoryButton instanceof HTMLButtonElement) {
            clearHistory(clearHistoryButton);
            return;
        }

        const copyButton = target.closest('[data-license-copy]');
        if (copyButton instanceof HTMLButtonElement) {
            const licenseId = Number.parseInt(copyButton.dataset.licenseCopy || '', 10);
            if (Number.isFinite(licenseId)) {
                copyLicenseKey(licenseId, copyButton);
            }
        }
    });
}

function updateStock(productId, delta, button) {
    const quantity = document.getElementById(`qty-${productId}`);
    setButtonBusy(button, true);

    fetch(`/inventory/stock/${productId}`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': getAntiForgeryToken()
        },
        body: JSON.stringify({ delta })
    })
        .then((response) => {
            if (!response.ok) {
                throw new Error('Request failed');
            }
            return response.json();
        })
        .then((data) => {
            if (quantity) {
                quantity.textContent = data.newQuantity;
            }

            const row = document.querySelector(`tr[data-product-id="${productId}"]`);
            const statusText = data.isOutOfStock
                ? 'Out of stock'
                : data.isLowStock
                    ? `Below minimum (${row?.dataset.minStock || '0'})`
                    : `${data.newQuantity} in stock`;
            if (row) {
                row.classList.remove('dt-row-low-stock', 'dt-row-out-of-stock');
                if (data.isOutOfStock) {
                    row.classList.add('dt-row-out-of-stock');
                } else if (data.isLowStock) {
                    row.classList.add('dt-row-low-stock');
                }
                row.dataset.stockState = data.isOutOfStock ? 'out' : data.isLowStock ? 'low' : 'healthy';

                const statusNote = row.querySelector('.dt-status-note');
                if (statusNote instanceof HTMLElement) {
                    statusNote.classList.remove('danger', 'warning', 'success');
                    if (data.isOutOfStock) {
                        statusNote.classList.add('danger');
                    } else if (data.isLowStock) {
                        statusNote.classList.add('warning');
                    } else {
                        statusNote.classList.add('success');
                    }
                    statusNote.textContent = statusText;
                }

                if (row.dataset.usesStockSubtitle === 'true') {
                    const subtitle = row.querySelector('[data-row-subtitle]');
                    if (subtitle instanceof HTMLElement) {
                        subtitle.textContent = statusText;
                    }
                }
            }

            const toastMessage = data.isOutOfStock
                ? 'Stock updated. This item is now out of stock.'
                : data.isLowStock
                    ? 'Stock updated. This item is now low on stock.'
                    : 'Stock updated.';
            const toastType = data.isOutOfStock || data.isLowStock ? 'warning' : 'success';
            showToast(toastMessage, toastType);
        })
        .catch(() => showToast('Failed to update stock.', 'error'))
        .finally(() => {
            setButtonBusy(button, false);
        });
}

function toggleFavorite(productId, button) {
    setButtonBusy(button, true);

    fetch(`/inventory/toggle-fav/${productId}`, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json',
            'RequestVerificationToken': getAntiForgeryToken()
        }
    })
        .then((response) => {
            if (!response.ok) {
                throw new Error('Request failed');
            }
            return response.json();
        })
        .then((data) => {
            const icon = document.getElementById(`fav-${productId}`);
            const row = document.querySelector(`tr[data-product-id="${productId}"]`);
            if (button) {
                button.classList.toggle('active', data.isFavorite);
            }
            if (icon) {
                icon.className = `${data.isFavorite ? 'fas' : 'far'} fa-star`;
            }
            if (row instanceof HTMLElement) {
                row.dataset.favorite = data.isFavorite ? 'true' : 'false';
                const favoriteBadge = row.querySelector('[data-favorite-badge]');
                if (favoriteBadge instanceof HTMLElement) {
                    favoriteBadge.hidden = !data.isFavorite;
                }
            }
            showToast(data.isFavorite ? 'Marked as favorite.' : 'Removed from favorites.', 'success');
        })
        .catch(() => showToast('Failed to update favorite state.', 'error'))
        .finally(() => {
            setButtonBusy(button, false);
        });
}

function initImageUpload() {
    const uploadArea = document.getElementById('uploadArea');
    const fileInput = document.getElementById('imageInput');
    const preview = document.getElementById('imagePreview');
    if (!uploadArea || !fileInput) {
        return;
    }

    const revealPreview = (file) => {
        if (!preview || !file || !file.type.startsWith('image/')) {
            return;
        }

        if (file.size > 5 * 1024 * 1024) {
            showToast('Images must be smaller than 5 MB.', 'error');
            fileInput.value = '';
            uploadArea.classList.remove('has-file');
            preview.hidden = true;
            return;
        }

        const reader = new FileReader();
        reader.onload = (event) => {
            preview.src = event.target?.result || '';
            preview.hidden = false;
            uploadArea.classList.add('has-file');
        };
        reader.readAsDataURL(file);
    };

    uploadArea.addEventListener('click', () => fileInput.click());
    uploadArea.addEventListener('dragover', (event) => {
        event.preventDefault();
        uploadArea.classList.add('dragging');
    });
    uploadArea.addEventListener('dragleave', () => uploadArea.classList.remove('dragging'));
    uploadArea.addEventListener('drop', (event) => {
        event.preventDefault();
        uploadArea.classList.remove('dragging');
        if (event.dataTransfer?.files?.length) {
            fileInput.files = event.dataTransfer.files;
            revealPreview(fileInput.files[0]);
        }
    });
    fileInput.addEventListener('change', () => {
        if (fileInput.files?.length) {
            revealPreview(fileInput.files[0]);
        }
    });
}

function initNewCategory() {
    const categorySelect = document.getElementById('categorySelect');
    const newCategoryDiv = document.getElementById('newCategoryDiv');
    if (!categorySelect || !newCategoryDiv) {
        return;
    }

    const toggleField = () => {
        const isNewCategory = categorySelect.value === '__new__';
        newCategoryDiv.hidden = !isNewCategory;
        newCategoryDiv.classList.toggle('show', isNewCategory);
        if (isNewCategory) {
            newCategoryDiv.querySelector('input')?.focus();
        }
    };

    toggleField();
    categorySelect.addEventListener('change', toggleField);
}

function getThemeColors() {
    const styles = getComputedStyle(document.documentElement);
    return {
        textPrimary: styles.getPropertyValue('--text-primary').trim(),
        textSecondary: styles.getPropertyValue('--text-secondary').trim(),
        border: styles.getPropertyValue('--border-default').trim(),
        surface: styles.getPropertyValue('--bg-canvas').trim(),
        palette: [
            styles.getPropertyValue('--chart-accent-1').trim(),
            styles.getPropertyValue('--chart-accent-2').trim(),
            styles.getPropertyValue('--chart-accent-3').trim(),
            styles.getPropertyValue('--chart-accent-4').trim(),
            styles.getPropertyValue('--chart-accent-5').trim(),
            styles.getPropertyValue('--chart-accent-6').trim()
        ]
    };
}

function renderDashboardChart() {
    const canvas = document.getElementById('categoryChart');
    if (!canvas || !dashboardData || typeof Chart === 'undefined') {
        return;
    }

    if (!dashboardData.categories.length || !dashboardData.counts.length) {
        if (dashboardChart) {
            dashboardChart.destroy();
            dashboardChart = null;
        }
        return;
    }

    const colors = getThemeColors();
    if (dashboardChart) {
        dashboardChart.destroy();
    }

    dashboardChart = new Chart(canvas, {
        type: 'doughnut',
        data: {
            labels: dashboardData.categories,
            datasets: [
                {
                    data: dashboardData.counts,
                    backgroundColor: colors.palette,
                    borderColor: colors.surface,
                    borderWidth: 4,
                    hoverOffset: 8
                }
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            cutout: '66%',
            plugins: {
                legend: {
                    position: 'right',
                    labels: {
                        color: colors.textPrimary,
                        padding: 16,
                        usePointStyle: true,
                        pointStyle: 'circle',
                        font: {
                            family: 'Inter, system-ui, sans-serif',
                            size: 12,
                            weight: '600'
                        }
                    }
                },
                tooltip: {
                    backgroundColor: colors.surface,
                    titleColor: colors.textPrimary,
                    bodyColor: colors.textSecondary,
                    borderColor: colors.border,
                    borderWidth: 1,
                    cornerRadius: 12,
                    padding: 12
                }
            }
        }
    });
}

function initDashboardChart(categories, counts) {
    dashboardData = { categories, counts };
    renderDashboardChart();
}

function escapeHtml(value) {
    return String(value ?? '')
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#39;');
}

function getDashboardMetricElement(name) {
    return document.querySelector(`[data-dashboard-metric="${name}"]`);
}

function readDashboardMetricValue(name) {
    const text = getDashboardMetricElement(name)?.textContent || '0';
    const match = text.replace(/,/g, '').match(/-?\d+(?:\.\d+)?/);
    return match ? Number.parseFloat(match[0]) : 0;
}

function collectDashboardSummary() {
    return {
        totalProducts: readDashboardMetricValue('total-products'),
        totalLicenses: readDashboardMetricValue('total-licenses'),
        lowStockCount: readDashboardMetricValue('low-stock'),
        outOfStockCount: readDashboardMetricValue('out-of-stock'),
        expiredLicensesCount: readDashboardMetricValue('expired-licenses'),
        expiringLicensesCount: readDashboardMetricValue('expiring-licenses'),
        criticalAlertsCount: readDashboardMetricValue('critical-alerts'),
        warningAlertsCount: readDashboardMetricValue('warning-alerts'),
        unassignedLicensesCount: readDashboardMetricValue('unassigned-licenses'),
        recentChangesTodayCount: readDashboardMetricValue('changes-today')
    };
}

function getDashboardFocusCopy(focus, summary) {
    if (!summary) {
        return '';
    }

    switch (focus) {
        case 'priority':
            return summary.criticalAlertsCount > 0
                ? `${summary.criticalAlertsCount} critical alert${summary.criticalAlertsCount === 1 ? '' : 's'} should be cleared first.`
                : summary.warningAlertsCount > 0
                    ? `${summary.warningAlertsCount} follow-up item${summary.warningAlertsCount === 1 ? '' : 's'} ${summary.warningAlertsCount === 1 ? 'is' : 'are'} next in the queue.`
                    : 'No urgent blockers are open; the queue is currently clear.';
        case 'stock':
            return summary.outOfStockCount > 0
                ? `${summary.outOfStockCount} product${summary.outOfStockCount === 1 ? '' : 's'} unavailable right now.`
                : summary.lowStockCount > 0
                    ? `${summary.lowStockCount} product${summary.lowStockCount === 1 ? ' is' : 's are'} below threshold.`
                    : 'Stock posture is stable right now.';
        case 'renewals':
            return summary.expiredLicensesCount > 0
                ? `${summary.expiredLicensesCount} expired license${summary.expiredLicensesCount === 1 ? ' needs' : 's need'} immediate follow-up.`
                : summary.expiringLicensesCount > 0
                    ? `${summary.expiringLicensesCount} license${summary.expiringLicensesCount === 1 ? ' is' : 's are'} close to renewal.`
                    : 'Renewal pressure is under control.';
        case 'activity':
            return summary.recentChangesTodayCount > 0
                ? `${summary.recentChangesTodayCount} change${summary.recentChangesTodayCount === 1 ? '' : 's'} landed in the last 24 hours.`
                : 'No recent operational changes were logged in the last 24 hours.';
        default:
            return summary.criticalAlertsCount > 0
                ? `${summary.criticalAlertsCount} critical alert${summary.criticalAlertsCount === 1 ? ' is' : 's are'} active now.`
                : summary.warningAlertsCount > 0
                    ? `${summary.warningAlertsCount} follow-up item${summary.warningAlertsCount === 1 ? ' is' : 's are'} queued next.`
                    : 'No urgent alerts are open right now.';
    }
}

function applyDashboardFocus(nextFocus, persist = true) {
    const root = document.querySelector('[data-dashboard-root]');
    if (!root) {
        return;
    }

    const allowedFocus = new Set(['all', 'stock', 'renewals', 'activity']);
    const focusPanels = {
        all: null,
        stock: new Set(['overview', 'stock']),
        renewals: new Set(['overview', 'renewals', 'command']),
        activity: new Set(['overview', 'activity'])
    };
    const focus = allowedFocus.has(nextFocus) ? nextFocus : 'all';
    root.dataset.dashboardFocus = focus;

    const visiblePanels = focusPanels[focus];
    document.querySelectorAll('[data-dashboard-panel]').forEach((panel) => {
        if (!(panel instanceof HTMLElement)) {
            return;
        }

        const panelName = panel.dataset.dashboardPanel || '';
        const shouldShow = !visiblePanels || visiblePanels.has(panelName);
        panel.hidden = !shouldShow;
        panel.setAttribute('aria-hidden', String(!shouldShow));
    });

    document.querySelectorAll('[data-dashboard-focus-trigger]').forEach((button) => {
        if (!(button instanceof HTMLButtonElement)) {
            return;
        }

        const isActive = (button.dataset.dashboardFocusTrigger || 'all') === focus;
        button.classList.toggle('is-active', isActive);
        button.setAttribute('aria-pressed', String(isActive));
    });

    const summary = dashboardSummary || collectDashboardSummary();
    const copy = getDashboardFocusCopy(focus, summary);
    document.querySelectorAll('[data-dashboard-focus-label], [data-dashboard-focus-copy]').forEach((element) => {
        element.textContent = copy;
    });

    if (persist) {
        window.localStorage.setItem('dt-dashboard-focus', focus);
    }
}

function setDashboardMetric(name, value) {
    document.querySelectorAll(`[data-dashboard-metric="${name}"]`).forEach((element) => {
        element.textContent = value;
        if (element instanceof HTMLElement) {
            element.classList.remove('is-flash');
            void element.offsetWidth;
            element.classList.add('is-flash');
        }
    });
}

function setDashboardText(selector, value) {
    document.querySelectorAll(selector).forEach((element) => {
        element.textContent = value;
        if (element instanceof HTMLElement) {
            element.classList.remove('is-flash');
            void element.offsetWidth;
            element.classList.add('is-flash');
        }
    });
}

function renderDashboardCategorySummary(labels, counts) {
    const container = document.querySelector('[data-dashboard-category-list]');
    if (!container) {
        return;
    }

    const pairs = labels.map((label, index) => ({ label, count: counts[index] || 0 }))
        .sort((left, right) => right.count - left.count)
        .slice(0, 5);

    container.innerHTML = pairs.map((item) => `
        <li>
            <span>${escapeHtml(item.label)}</span>
            <strong>${escapeHtml(item.count)}</strong>
        </li>`).join('');
}

function renderDashboardStockAlerts(items) {
    const container = document.querySelector('[data-dashboard-stock-list]');
    if (!container) {
        return;
    }

    if (!items?.length) {
        container.innerHTML = `
            <div class="dt-empty-state dt-empty-state-inline">
                <i class="fas fa-check"></i>
                <h3>No stock blockers</h3>
                <p>The catalog is operating above the defined thresholds right now.</p>
            </div>`;
        return;
    }

    container.innerHTML = items.map((item) => `
        <article class="dt-watch-item" data-search-terms="${escapeHtml(`${item.name} ${item.category} ${item.location} ${item.quantityLabel} ${item.minStock}`.toLowerCase())}">
            <div class="dt-watch-item-main">
                <div>
                    <span class="dt-watch-item-kicker">${escapeHtml(item.category)}</span>
                    <strong>${escapeHtml(item.name)}</strong>
                    <p>${escapeHtml(item.location)}</p>
                </div>
                <span class="dt-badge ${item.state === 'critical' ? 'dt-badge-expired' : 'dt-badge-expiring'}">${escapeHtml(item.stateLabel)}</span>
            </div>
            <div class="dt-watch-item-meta">
                <span>${escapeHtml(item.quantityLabel)} · Min ${escapeHtml(item.minStock)}</span>
                <a href="${escapeHtml(item.href)}" class="dt-widget-link">Open item</a>
            </div>
        </article>`).join('');
}

function renderDashboardRenewals(items) {
    const container = document.querySelector('[data-dashboard-renewal-list]');
    if (!container) {
        return;
    }

    if (!items?.length) {
        container.innerHTML = `
            <div class="dt-empty-state dt-empty-state-inline">
                <i class="fas fa-shield-halved"></i>
                <h3>No urgent renewals</h3>
                <p>The current license register is clear of immediate renewal pressure.</p>
            </div>`;
        return;
    }

    container.innerHTML = items.map((item) => `
        <article class="dt-watch-item" data-search-terms="${escapeHtml(`${item.softwareName} ${item.assignedTo} ${item.maskedKey} ${item.statusLabel}`.toLowerCase())}">
            <div class="dt-watch-item-main">
                <div>
                    <span class="dt-watch-item-kicker">${escapeHtml(item.assignedTo)}</span>
                    <strong>${escapeHtml(item.softwareName)}</strong>
                    <p>${escapeHtml(item.maskedKey)}</p>
                </div>
                <span class="dt-badge ${item.state === 'critical' ? 'dt-badge-expired' : 'dt-badge-expiring'}">${escapeHtml(item.statusLabel)}</span>
            </div>
            <div class="dt-watch-item-meta">
                <span>${escapeHtml(item.expiryLabel)}</span>
                <a href="${escapeHtml(item.href)}" class="dt-widget-link">Open record</a>
            </div>
        </article>`).join('');
}

function renderDashboardActivity(items) {
    const container = document.querySelector('[data-dashboard-activity-list]');
    if (!container) {
        return;
    }

    if (!items?.length) {
        container.innerHTML = `
            <div class="dt-empty-state dt-empty-state-inline">
                <i class="fas fa-wave-square"></i>
                <h3>No activity yet</h3>
                <p>Changes will appear here as the workspace starts being used.</p>
            </div>`;
        return;
    }

    container.innerHTML = items.map((item) => `
        <article class="dt-activity-item" data-search-terms="${escapeHtml(`${item.operation} ${item.entityType} ${item.entityName} ${item.details || ''} ${item.username}`.toLowerCase())}">
            <div class="dt-activity-icon">
                <i class="fas ${escapeHtml(item.icon)}"></i>
            </div>
            <div class="dt-activity-body">
                <div class="dt-activity-top">
                    <div class="dt-activity-tags">
                        <span class="dt-history-badge ${escapeHtml(item.badge)}">${escapeHtml(item.label)}</span>
                        <span class="dt-chip">${escapeHtml(item.entityType)}</span>
                    </div>
                    <time class="dt-history-time">${escapeHtml(item.timeLabel)}</time>
                </div>
                <p class="dt-activity-copy"><strong>${escapeHtml(item.entityName)}</strong>${item.details ? ` — ${escapeHtml(item.details)}` : ''}</p>
                <div class="dt-activity-meta">
                    <span><i class="fas fa-user"></i>${escapeHtml(item.username)}</span>
                    <span><i class="fas fa-calendar-days"></i>${escapeHtml(item.dateLabel)}</span>
                </div>
            </div>
        </article>`).join('');
}

function toggleDashboardChartState(labels) {
    const hasData = Array.isArray(labels) && labels.length > 0;
    const empty = document.querySelector('[data-dashboard-chart-empty]');
    const area = document.querySelector('[data-dashboard-chart-area]');
    if (empty) {
        empty.hidden = hasData;
    }
    if (area) {
        area.hidden = !hasData;
    }
}

function setDashboardRefreshState(isLoading) {
    document.querySelectorAll('[data-dashboard-refresh]').forEach((button) => {
        if (!(button instanceof HTMLButtonElement)) {
            return;
        }

        const icon = button.querySelector('i');
        const original = button.dataset.iconClass || icon?.className || 'fas fa-rotate-right';
        button.dataset.iconClass = original;
        button.disabled = isLoading;
        button.classList.toggle('is-loading', isLoading);
        if (icon) {
            icon.className = isLoading ? 'fas fa-spinner fa-spin' : original;
        }
    });
}

function updateDashboardUi(payload) {
    if (!payload?.summary) {
        return;
    }

    dashboardSummary = payload.summary;
    const root = document.querySelector('[data-dashboard-root]');
    if (root instanceof HTMLElement && payload.summary.boardTone) {
        root.dataset.dashboardTone = payload.summary.boardTone;
    }

    setDashboardMetric('total-products', payload.summary.totalProducts);
    setDashboardMetric('total-licenses', payload.summary.totalLicenses);
    setDashboardMetric('critical-alerts', payload.summary.criticalAlertsCount + payload.summary.warningAlertsCount);
    setDashboardMetric('warning-alerts', payload.summary.warningAlertsCount);
    setDashboardMetric('stock-attention', payload.summary.stockAttentionCount);
    setDashboardMetric('renewal-pressure', payload.summary.renewalPressureCount);
    setDashboardMetric('favorite-products', payload.summary.favoriteProductsCount);
    setDashboardMetric('changes-today', payload.summary.recentChangesTodayCount);
    setDashboardMetric('healthy-stock', payload.summary.healthyStockCount);
    setDashboardMetric('assigned-licenses', payload.summary.assignedLicensesCount);
    setDashboardMetric('unassigned-licenses', payload.summary.unassignedLicensesCount);
    setDashboardMetric('out-of-stock', payload.summary.outOfStockCount);
    setDashboardMetric('low-stock', payload.summary.lowStockCount);
    setDashboardMetric('expired-licenses', payload.summary.expiredLicensesCount);
    setDashboardMetric('expiring-licenses', payload.summary.expiringLicensesCount);
    setDashboardMetric('average-stock-display', payload.summary.averageStockDisplay);
    setDashboardMetric('average-price-display', payload.summary.averagePriceDisplay);

    setDashboardText('[data-dashboard-status]', payload.summary.stockStatus);
    setDashboardText('[data-dashboard-health-label]', payload.summary.boardLabel);
    setDashboardText('[data-dashboard-health-copy]', payload.summary.boardCopy);
    setDashboardText('[data-dashboard-timestamp]', payload.summary.lastUpdatedLabel);
    setDashboardText('[data-dashboard-last-updated-time]', payload.summary.lastUpdatedLabel);
    setDashboardText('[data-dashboard-alert-chip]', `${payload.summary.criticalAlertsCount + payload.summary.warningAlertsCount} items need attention`);
    setDashboardText('[data-dashboard-category-count]', payload.categoryDistribution.labels.length ? `${payload.categoryDistribution.labels.length} categories` : 'No categories yet');

    document.querySelectorAll('[data-dashboard-timestamp], [data-dashboard-last-updated-time]').forEach((element) => {
        element.setAttribute('datetime', payload.summary.lastUpdatedIso);
    });

    renderDashboardCategorySummary(payload.categoryDistribution.labels, payload.categoryDistribution.counts);
    renderDashboardStockAlerts(payload.stockAlerts);
    renderDashboardRenewals(payload.renewals);
    renderDashboardActivity(payload.recentOperations);
    toggleDashboardChartState(payload.categoryDistribution.labels);
    initDashboardChart(payload.categoryDistribution.labels, payload.categoryDistribution.counts);
    applyDashboardFocus(document.querySelector('[data-dashboard-root]')?.dataset.dashboardFocus || 'all', false);
    filterSearchTargets();
}

function refreshDashboard(root) {
    if (!(root instanceof HTMLElement)) {
        return Promise.resolve();
    }

    const endpoint = root.dataset.dashboardEndpoint || '/home/stats-json';
    setDashboardRefreshState(true);

    return fetch(endpoint, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
        .then(async (response) => {
            const payload = await response.json().catch(() => null);
            if (!response.ok) {
                throw new Error(payload?.message || 'Failed to refresh the dashboard.');
            }
            return payload;
        })
        .then((payload) => {
            updateDashboardUi(payload);
            showToast('Dashboard refreshed.', 'success');
        })
        .catch((error) => showToast(error instanceof Error ? error.message : 'Failed to refresh the dashboard.', 'error'))
        .finally(() => setDashboardRefreshState(false));
}

function initDashboardWorkspace() {
    const root = document.querySelector('[data-dashboard-root]');
    if (!(root instanceof HTMLElement)) {
        return;
    }

    dashboardSummary = collectDashboardSummary();
    toggleDashboardChartState(dashboardData?.categories || []);

    const focusButtons = Array.from(document.querySelectorAll('[data-dashboard-focus-trigger]'))
        .filter((button) => button instanceof HTMLButtonElement);
    if (focusButtons.length > 0) {
        const savedFocus = window.localStorage.getItem('dt-dashboard-focus') || root.dataset.dashboardFocus || 'all';
        applyDashboardFocus(savedFocus, false);

        focusButtons.forEach((button) => {
            button.addEventListener('click', () => {
                applyDashboardFocus(button.dataset.dashboardFocusTrigger || 'all');
            });
        });
    } else {
        root.dataset.dashboardFocus = 'all';
        window.localStorage.removeItem('dt-dashboard-focus');
    }

    document.querySelectorAll('[data-dashboard-refresh]').forEach((button) => {
        if (!(button instanceof HTMLButtonElement)) {
            return;
        }

        button.addEventListener('click', () => {
            refreshDashboard(root);
        });
    });
}

document.addEventListener('dt-themechange', renderDashboardChart);
document.addEventListener('dt-accentchange', renderDashboardChart);

function initToastsFromServer() {
    const success = document.getElementById('server-toast-success')?.value;
    const error = document.getElementById('server-toast-error')?.value;
    const warning = document.getElementById('server-toast-warning')?.value;

    window.setTimeout(() => {
        if (success) {
            showToast(success, 'success');
        }
        if (error) {
            showToast(error, 'error');
        }
        if (warning) {
            showToast(warning, 'warning');
        }
    }, 220);
}

function initRippleEffect() {
    document.addEventListener('click', (event) => {
        const button = event.target.closest('.dt-btn');
        if (!button) {
            return;
        }

        const ripple = document.createElement('span');
        ripple.className = 'dt-ripple';
        const rect = button.getBoundingClientRect();
        const size = Math.max(rect.width, rect.height);
        ripple.style.position = 'absolute';
        ripple.style.width = `${size}px`;
        ripple.style.height = `${size}px`;
        ripple.style.left = `${event.clientX - rect.left - size / 2}px`;
        ripple.style.top = `${event.clientY - rect.top - size / 2}px`;
        ripple.style.borderRadius = '50%';
        ripple.style.background = 'rgba(255,255,255,0.22)';
        ripple.style.transform = 'scale(0)';
        ripple.style.animation = 'fadeInUp 320ms ease';
        ripple.style.pointerEvents = 'none';
        button.appendChild(ripple);
        window.setTimeout(() => ripple.remove(), 300);
    });
}

function initCountUpAnimations(scope = document) {
    scope.querySelectorAll('[data-count-up]').forEach((element) => {
        if (!(element instanceof HTMLElement) || element.dataset.counted === 'true') {
            return;
        }

        const raw = element.textContent?.trim() || '';
        const match = raw.match(/([\d,.]+)/);
        if (!match) {
            element.dataset.counted = 'true';
            return;
        }

        const targetString = match[1];
        const target = Number.parseFloat(targetString.replace(/,/g, ''));
        if (!Number.isFinite(target) || target === 0) {
            element.dataset.counted = 'true';
            return;
        }

        const prefix = raw.slice(0, raw.indexOf(targetString));
        const suffix = raw.slice(raw.indexOf(targetString) + targetString.length);
        const decimals = targetString.includes('.') ? targetString.split('.')[1].length : 0;
        const start = performance.now();
        const duration = 700;

        const animate = (currentTime) => {
            const progress = Math.min((currentTime - start) / duration, 1);
            const eased = 1 - Math.pow(1 - progress, 3);
            const value = (target * eased).toFixed(decimals).replace(/\B(?=(\d{3})+(?!\d))/g, ',');
            element.textContent = `${prefix}${value}${suffix}`;
            if (progress < 1) {
                requestAnimationFrame(animate);
            }
        };

        element.dataset.counted = 'true';
        element.textContent = `${prefix}0${suffix}`;
        requestAnimationFrame(animate);
    });
}

function initKeyboardShortcuts() {
    document.addEventListener('keydown', (event) => {
        if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
            event.preventDefault();
            const search = document.getElementById('globalSearch');
            if (search instanceof HTMLInputElement) {
                search.focus();
                search.select();
            }
        }

        if (event.key === 'Escape') {
            if (isConfirmModalOpen()) {
                event.preventDefault();
                closeConfirmModal();
                return;
            }

            const sidebar = document.getElementById('sidebar');
            const overlay = document.getElementById('sidebarOverlay');
            const toggle = document.getElementById('sidebarToggle');
            if (sidebar?.classList.contains('show')) {
                sidebar.classList.remove('show');
                overlay?.classList.remove('show');
                toggle?.setAttribute('aria-expanded', 'false');
            }
        }
    });
}

function initDashboardTimestampPulse() {
    if (!document.querySelector('[data-dashboard-timestamp], [data-dashboard-last-updated-time]')) {
        return;
    }

    window.setInterval(() => {
        document.querySelectorAll('[data-dashboard-timestamp], [data-dashboard-last-updated-time]').forEach((timestamp) => {
            if (!(timestamp instanceof HTMLElement)) {
                return;
            }

            timestamp.style.opacity = '0.7';
            window.setTimeout(() => {
                timestamp.style.opacity = '1';
            }, 220);
        });
    }, 60000);
}
