(() => {
    const maxMoney = 99999999.99;

    function fieldLabel(input) {
        if (input.id) {
            const explicit = document.querySelector(`label[for="${CSS.escape(input.id)}"]`);
            if (explicit) {
                return explicit.textContent.replace(/\*/g, '').trim();
            }
        }

        const cell = input.closest('td');
        if (cell) {
            let node = cell.previousElementSibling;
            while (node) {
                if (node.tagName === 'TH') {
                    return node.textContent.trim();
                }
                node = node.previousElementSibling;
            }
        }

        const group = input.closest('.mb-3, .col-md-3, .col-md-4, .col-md-6, .col-6, .profile-field, .form-floating');
        const label = group && group.querySelector('label, .input-group-text, .form-label');
        if (label) {
            return label.textContent.replace(/\*/g, '').trim();
        }

        return 'This field';
    }

    function leafName(input) {
        const name = input.name || input.id || '';
        const parts = name.split('.');
        return parts[parts.length - 1];
    }

    function fieldKind(input) {
        if (input.type === 'date') {
            return 'date';
        }

        const leaf = leafName(input);
        if (input.dataset.validate === 'int' || leaf === 'GuestCount') {
            return 'int';
        }

        if (input.classList.contains('hour-input')) {
            return 'hours';
        }

        if (input.classList.contains('invoice-money') || leaf === 'TotalSale'
            || /Rate$|RatePerHour$|Tax$|VacationPayPercent$|OtHoursLimit$/.test(leaf)) {
            return 'positive-money';
        }

        if (input.classList.contains('sales-input') || input.classList.contains('ti-input')
            || input.classList.contains('money-input') || input.classList.contains('calc-input')
            || input.getAttribute('inputmode') === 'decimal') {
            return 'money';
        }

        return null;
    }

    function moneyOk(value, allowNegative) {
        const cleaned = value.trim().replace(/,/g, '');
        if (!/^(-?)(\d{1,8})(\.\d{1,2})?$/.test(cleaned)) {
            return false;
        }

        if (cleaned.startsWith('-') && !allowNegative) {
            return false;
        }

        const number = Number(cleaned);
        const min = allowNegative ? -maxMoney : 0;
        return Number.isFinite(number) && number >= min && number <= maxMoney;
    }

    function dateOk(value) {
        const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
        if (!match) {
            return false;
        }

        const year = Number(match[1]);
        const month = Number(match[2]);
        const day = Number(match[3]);
        const date = new Date(Date.UTC(year, month - 1, day));
        return date.getUTCFullYear() === year
            && date.getUTCMonth() === month - 1
            && date.getUTCDate() === day
            && year >= 2000
            && year <= 2100;
    }

    function problemsFor(input) {
        if (input.type === 'checkbox' && input.name === 'DocumentsDeclared' && !input.disabled && !input.checked) {
            return ['Confirm that all relevant documents have been scanned and placed on cloud.'];
        }

        if (input.disabled || input.readOnly || input.type === 'hidden' || input.type === 'checkbox' || input.type === 'radio' || input.type === 'file') {
            return [];
        }

        const value = input.value.trim();
        const label = fieldLabel(input);
        const problems = [];
        if (input.required && value === '') {
            problems.push(`${label} is required.`);
        }

        if (input.maxLength > 0 && value.length > input.maxLength) {
            problems.push(`${label} must be ${input.maxLength} characters or less.`);
        }

        const kind = fieldKind(input);
        if (value !== '' && kind === 'money' && !moneyOk(value, true)) {
            problems.push(`${label} must be a number from -99,999,999.99 to 99,999,999.99 with up to 2 decimal places.`);
        }

        if (kind === 'positive-money' && leafName(input) === 'TotalSale') {
            const noSale = input.form && input.form.elements.namedItem('NoSale');
            const number = Number(value.replace(/,/g, ''));
            if (noSale && noSale.checked) {
                if (value !== '' && !moneyOk(value, false)) {
                    problems.push(`${label} must be a number from 0 to 99,999,999.99 with up to 2 decimal places.`);
                }
            } else if (!(moneyOk(value, false) && number > 0)) {
                problems.push('Enter the total sale from 0.01 to 99,999,999.99 with up to 2 decimal places.');
            }
        } else if (value !== '' && kind === 'positive-money' && !moneyOk(value, false)) {
            problems.push(`${label} must be a number from 0 to 99,999,999.99 with up to 2 decimal places.`);
        }

        if (value !== '' && kind === 'hours') {
            const cleaned = value.replace(/,/g, '');
            const number = Number(cleaned);
            if (!moneyOk(cleaned, false) || number > 24) {
                problems.push(`${label} must be hours from 0 to 24 with up to 2 decimal places.`);
            }
        }

        if (value !== '' && kind === 'int' && !/^\d{1,6}$/.test(value)) {
            problems.push(`${label} must be a whole number from 0 to 999,999.`);
        }

        if (value !== '' && kind === 'date' && !dateOk(value)) {
            problems.push(`${label} must be a real date from 2000 to 2100.`);
        }

        return problems;
    }

    document.addEventListener('submit', event => {
        const form = event.target;
        if (!(form instanceof HTMLFormElement)) {
            return;
        }

        form.querySelectorAll('.is-invalid').forEach(input => input.classList.remove('is-invalid'));
        const problems = [];
        let first = null;
        Array.from(form.elements).forEach(input => {
            if (!(input instanceof HTMLInputElement || input instanceof HTMLSelectElement || input instanceof HTMLTextAreaElement)) {
                return;
            }

            const found = problemsFor(input);
            if (found.length === 0) {
                return;
            }

            input.classList.add('is-invalid');
            first = first || input;
            found.forEach(problem => {
                if (problems.length < 5 && !problems.includes(problem)) {
                    problems.push(problem);
                }
            });
        });

        let box = form.querySelector('.form-validation');
        if (problems.length === 0) {
            if (box) {
                box.remove();
            }
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        if (!box) {
            box = document.createElement('div');
            box.className = 'alert alert-danger form-validation';
            form.prepend(box);
        }

        box.textContent = problems.join(' ');
        if (first) {
            first.focus();
        }
        box.scrollIntoView({ block: 'nearest' });
    }, true);

    document.querySelectorAll('input[type="date"]').forEach(input => {
        if (!input.min) {
            input.min = '2000-01-01';
        }
        if (!input.max) {
            input.max = '2100-12-31';
        }
    });

    const alerts = document.querySelectorAll('.alert.alert-dismissible:not(.form-validation)');
    alerts.forEach(alert => {
        setTimeout(() => {
            const close = bootstrap.Alert.getOrCreateInstance(alert);
            close.close();
        }, 6000);
    });

    document.querySelectorAll('.invoice-grid input[type="date"]').forEach(input => {
        const markDate = () => input.classList.toggle('has-value', input.value !== '');
        input.addEventListener('change', markDate);
        input.addEventListener('input', markDate);
        markDate();
    });

    const mobileSidebar = document.getElementById('mobileSidebar');
    if (mobileSidebar) {
        mobileSidebar.querySelectorAll('a.nav-link').forEach(link => {
            link.addEventListener('click', () => {
                const menu = bootstrap.Offcanvas.getInstance(mobileSidebar);
                if (menu) {
                    menu.hide();
                }
            });
        });
    }
})();
