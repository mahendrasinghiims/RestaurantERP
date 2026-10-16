(() => {
    const alerts = document.querySelectorAll('.alert');
    alerts.forEach(alert => {
        setTimeout(() => {
            const close = bootstrap.Alert.getOrCreateInstance(alert);
            close.close();
        }, 6000);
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
