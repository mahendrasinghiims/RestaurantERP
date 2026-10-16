(() => {
    const alerts = document.querySelectorAll('.alert');
    alerts.forEach(alert => {
        setTimeout(() => {
            const close = bootstrap.Alert.getOrCreateInstance(alert);
            close.close();
        }, 6000);
    });
})();
