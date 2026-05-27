document.addEventListener('DOMContentLoaded', () => {
  window.toastr = {
    success: (message) => showToast(message, 'text-bg-success'),
    error: (message) => showToast(message, 'text-bg-danger'),
    info: (message) => showToast(message, 'text-bg-primary')
  };

  document.querySelectorAll('.app-toast').forEach((toast) => {
    bootstrap.Toast.getOrCreateInstance(toast).show();
  });

  const layoutShell = document.querySelector('[data-layout-shell]');
  const layoutToggleButtons = document.querySelectorAll('[data-layout-toggle]');
  const layoutStorageKey = 'navigation:layout';

  function positionTopNavSubmenu(menu) {
    if (!layoutShell?.classList.contains('top-nav-mode')) {
      menu.style.removeProperty('--submenu-left');
      menu.style.removeProperty('--submenu-top');
      return;
    }

    const trigger = document.querySelector(`[data-bs-target="#${menu.id}"]`);
    if (!trigger) {
      menu.style.removeProperty('--submenu-left');
      menu.style.removeProperty('--submenu-top');
      return;
    }

    const triggerRect = trigger.getBoundingClientRect();
    menu.style.setProperty('--submenu-left', `${Math.max(8, triggerRect.left)}px`);
    menu.style.setProperty('--submenu-top', `${triggerRect.bottom + 8}px`);
  }

  function closeAllSubmenus() {
    document.querySelectorAll('.nav-submenu').forEach((menu) => {
      localStorage.setItem(`sidebar:${menu.id}`, 'closed');
      if (menu.classList.contains('show') || menu.classList.contains('collapsing')) {
        bootstrap.Collapse.getOrCreateInstance(menu, { toggle: false }).hide();
      }
      document.querySelector(`[data-bs-target="#${menu.id}"]`)?.setAttribute('aria-expanded', 'false');
      menu.style.removeProperty('--submenu-left');
      menu.style.removeProperty('--submenu-top');
    });
  }

  function syncNavigationLayout(mode, closeMenus = false) {
    const isTopNav = mode === 'top';
    if (closeMenus) {
      closeAllSubmenus();
    }

    layoutShell?.classList.toggle('top-nav-mode', isTopNav);
    layoutToggleButtons.forEach((button) => {
      button.setAttribute('aria-pressed', String(isTopNav));
      button.title = isTopNav ? 'Switch to side menu' : 'Switch to top menu';
      button.setAttribute('aria-label', button.title);
      const text = button.querySelector('.layout-toggle-text');
      if (text) {
        text.textContent = isTopNav ? 'Side Menu' : 'Top Menu';
      }
    });

    if (!closeMenus) {
      document.querySelectorAll('.nav-submenu.show').forEach(positionTopNavSubmenu);
    }
  }

  if (layoutShell) {
    const storedLayout = localStorage.getItem(layoutStorageKey) === 'top' ? 'top' : 'side';
    syncNavigationLayout(storedLayout);

    layoutToggleButtons.forEach((button) => {
      button.addEventListener('click', () => {
        const nextLayout = layoutShell.classList.contains('top-nav-mode') ? 'side' : 'top';
        localStorage.setItem(layoutStorageKey, nextLayout);
        syncNavigationLayout(nextLayout, true);
      });
    });

    window.addEventListener('resize', () => {
      document.querySelectorAll('.nav-submenu.show').forEach(positionTopNavSubmenu);
    });
  }

  document.querySelectorAll('.nav-submenu').forEach((menu) => {
    const storageKey = `sidebar:${menu.id}`;
    const storedState = localStorage.getItem(storageKey);
    const isTopNav = layoutShell?.classList.contains('top-nav-mode') === true;
    let shouldOpen = !isTopNav && storedState === 'open';

    if (!isTopNav && storedState !== 'closed' && !shouldOpen) {
      const currentPath = window.location.pathname.toLowerCase();
      shouldOpen = Array.from(menu.querySelectorAll('a[href]')).some((link) => {
        const href = new URL(link.href, window.location.origin).pathname.toLowerCase();
        return href === currentPath;
      });
    }

    if (shouldOpen) {
      menu.classList.add('show');
      document.querySelector(`[data-bs-target="#${menu.id}"]`)?.setAttribute('aria-expanded', 'true');
    }

    bootstrap.Collapse.getOrCreateInstance(menu, { toggle: false });

    menu.addEventListener('show.bs.collapse', () => {
      if (!layoutShell?.classList.contains('top-nav-mode')) {
        return;
      }

      document.querySelectorAll('.nav-submenu.show').forEach((openMenu) => {
        if (openMenu !== menu) {
          bootstrap.Collapse.getOrCreateInstance(openMenu, { toggle: false }).hide();
        }
      });
      positionTopNavSubmenu(menu);
    });
    menu.addEventListener('shown.bs.collapse', () => {
      localStorage.setItem(storageKey, 'open');
      positionTopNavSubmenu(menu);
    });
    menu.addEventListener('hidden.bs.collapse', () => localStorage.setItem(storageKey, 'closed'));

    menu.querySelectorAll('a[href]').forEach((link) => {
      link.addEventListener('click', () => localStorage.setItem(storageKey, 'open'));
    });
  });

  document.querySelectorAll('.nav-submenu.show').forEach(positionTopNavSubmenu);

  document.querySelectorAll('.sidebar-nav-pending').forEach((nav) => {
    nav.classList.remove('sidebar-nav-pending');
  });

  document.querySelectorAll('table').forEach((table) => {
    const headerCells = Array.from(table.querySelectorAll('thead th'));
    headerCells.forEach((headerCell, columnIndex) => {
      let title = (headerCell.textContent || '').trim().toLowerCase();
      const columnCells = Array.from(table.querySelectorAll('tbody tr'))
        .map((row) => row.children[columnIndex])
        .filter((cell) => !!cell);
      const hasActionButtons = columnCells.some((cell) => cell.querySelector('button, .btn, form'));
      const isActionHeader = title === 'action' || title === 'actions';

      if (!isActionHeader && !(title.length === 0 && hasActionButtons)) {
        return;
      }

      if (title.length === 0) {
        headerCell.textContent = 'Actions';
        title = 'actions';
      }

      headerCell.classList.add('text-center');
      columnCells.forEach((cell) => {
        cell.classList.add('text-center');
      });
    });
  });

  document.querySelectorAll('table').forEach((table) => {
    const tbody = table.querySelector('tbody');
    if (!tbody) return;

    const rows = Array.from(tbody.querySelectorAll('tr'));
    const pageSize = 10;
    if (rows.length <= pageSize) return;

    let currentPage = 1;
    const totalPages = Math.ceil(rows.length / pageSize);
    const pager = document.createElement('div');
    pager.className = 'table-pager';

    const previous = document.createElement('button');
    previous.type = 'button';
    previous.className = 'btn btn-primary btn-sm';
    previous.textContent = 'Previous';

    const label = document.createElement('span');
    label.className = 'text-muted small';

    const next = document.createElement('button');
    next.type = 'button';
    next.className = 'btn btn-primary btn-sm';
    next.textContent = 'Next';

    pager.append(previous, label, next);
    table.insertAdjacentElement('afterend', pager);

    function render() {
      const start = (currentPage - 1) * pageSize;
      const end = start + pageSize;
      rows.forEach((row, index) => {
        row.style.display = index >= start && index < end ? '' : 'none';
      });
      label.textContent = `Page ${currentPage} of ${totalPages}`;
      previous.disabled = currentPage === 1;
      next.disabled = currentPage === totalPages;
    }

    previous.addEventListener('click', () => {
      currentPage = Math.max(1, currentPage - 1);
      render();
    });

    next.addEventListener('click', () => {
      currentPage = Math.min(totalPages, currentPage + 1);
      render();
    });

    render();
  });

  document.querySelectorAll('.modal form').forEach((form) => {
    form.noValidate = true;

    form.addEventListener('submit', (event) => {
      if (event.submitter?.hasAttribute('formnovalidate')) {
        return;
      }

      const invalidFields = getInvalidModalFields(form);
      if (invalidFields.length === 0) {
        clearModalValidation(form);
        return;
      }

      event.preventDefault();
      event.stopPropagation();
      showModalValidation(form, invalidFields);
    });

    form.querySelectorAll('input, select, textarea').forEach((field) => {
      field.addEventListener('input', () => clearFieldValidation(field));
      field.addEventListener('change', () => clearFieldValidation(field));
    });
  });

  const guestRows = document.getElementById('guestRows');
  const addGuestRow = document.getElementById('addGuestRow');
  if (guestRows && addGuestRow) {
    addGuestRow.addEventListener('click', () => {
      const index = guestRows.querySelectorAll('.guest-row').length;
      const firstRow = guestRows.querySelector('.guest-row');
      const clone = firstRow.cloneNode(true);
      clone.querySelectorAll('input, select').forEach((field) => {
        field.name = field.name.replace(/Guests\[\d+\]/, `Guests[${index}]`);
        field.value = '';
      });

      const removeButton = document.createElement('button');
      removeButton.type = 'button';
      removeButton.className = 'btn btn-warning btn-sm mt-2';
      removeButton.textContent = 'Remove Guest';
      removeButton.addEventListener('click', () => clone.remove());
      clone.appendChild(removeButton);
      guestRows.appendChild(clone);
    });
  }
});

function getInvalidModalFields(form) {
  const invalidFields = Array.from(form.querySelectorAll('input, select, textarea'))
    .filter((field) => {
      if (field.disabled || field.type === 'hidden' || field.type === 'button' || field.type === 'submit') {
        return false;
      }

      if (!field.required) {
        return false;
      }

      return !field.checkValidity();
    });

  form.querySelectorAll('.guest-row').forEach((row) => {
    const existingCustomer = row.querySelector('[name$=".ExistingCustomerId"]');
    const customerName = row.querySelector('.guest-customer-name');
    const relationship = row.querySelector('[name$=".RelationshipToPrimary"]');

    if (!existingCustomer?.value && customerName) {
      invalidFields.push(customerName);
    }

    if (relationship && !relationship.value) {
      invalidFields.push(relationship);
    }
  });

  return [...new Set(invalidFields)];
}

function showModalValidation(form, fields) {
  const modalBody = form.querySelector('.modal-body') || form;
  let summary = form.querySelector('.modal-validation-summary');
  if (!summary) {
    summary = document.createElement('div');
    summary.className = 'alert alert-danger modal-validation-summary';
    modalBody.prepend(summary);
  }

  const labels = fields.map(getFieldLabel);
  summary.innerHTML = `<strong>Please complete required fields.</strong><div>${labels.join(', ')}</div>`;

  fields.forEach((field) => {
    field.classList.add('is-invalid');
    field.setAttribute('aria-invalid', 'true');
  });

  fields[0].focus({ preventScroll: true });
  fields[0].scrollIntoView({ block: 'center', behavior: 'smooth' });
}

function clearFieldValidation(field) {
  if (field.checkValidity()) {
    field.classList.remove('is-invalid');
    field.removeAttribute('aria-invalid');
  }

  const form = field.closest('form');
  if (form && getInvalidModalFields(form).length === 0) {
    clearModalValidation(form);
  }
}

function clearModalValidation(form) {
  form.querySelector('.modal-validation-summary')?.remove();
  form.querySelectorAll('.is-invalid').forEach((field) => {
    field.classList.remove('is-invalid');
    field.removeAttribute('aria-invalid');
  });
}

function getFieldLabel(field) {
  if (field.id) {
    const explicitLabel = field.form?.querySelector(`label[for="${CSS.escape(field.id)}"]`);
    if (explicitLabel?.textContent.trim()) {
      return explicitLabel.textContent.trim();
    }
  }

  const wrapperLabel = field.closest('div')?.querySelector('.form-label, label');
  if (wrapperLabel?.textContent.trim()) {
    return wrapperLabel.textContent.trim();
  }

  return field.name || 'Required field';
}

function showToast(message, colorClass) {
  let container = document.querySelector('.toast-container');
  if (!container) {
    container = document.createElement('div');
    container.className = 'toast-container position-fixed top-0 end-0 p-3';
    document.body.appendChild(container);
  }

  const toast = document.createElement('div');
  toast.className = `toast app-toast ${colorClass}`;
  toast.setAttribute('role', 'alert');
  toast.setAttribute('data-bs-delay', '3500');
  toast.innerHTML = `<div class="toast-body">${message}</div>`;
  container.appendChild(toast);
  bootstrap.Toast.getOrCreateInstance(toast).show();
  toast.addEventListener('hidden.bs.toast', () => toast.remove());
}
