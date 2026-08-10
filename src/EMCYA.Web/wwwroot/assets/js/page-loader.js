/* ========================================
   OPTIMIZACIÓN DE CARGA DE PÁGINAS
   ======================================== */

(function() {
    'use strict';

    // Configuración
    const config = {
        loaderDelay: 100,      // Delay antes de mostrar loader (evita flash en páginas rápidas)
        prefetchDelay: 50,      // Delay para prefetch en hover
        transitionDuration: 200 // Duración de transiciones en ms
    };

    // Referencias DOM
    const overlayer = document.getElementById('overlayer');
    let loaderTimer = null;
    let prefetchTimer = null;

    // ============================================
    // LOADER DE TRANSICIÓN
    // ============================================

    function showLoader() {
        if (loaderTimer) return;
        
        loaderTimer = setTimeout(() => {
            if (overlayer) {
                overlayer.classList.add('show');
            }
        }, config.loaderDelay);
    }

    function hideLoader() {
        if (loaderTimer) {
            clearTimeout(loaderTimer);
            loaderTimer = null;
        }
        
        if (overlayer) {
            overlayer.classList.remove('show');
        }
    }

    // ============================================
    // PREFETCH DE PÁGINAS
    // ============================================

    const prefetchedUrls = new Set();

    function prefetchPage(url) {
        // No prefetch si ya se hizo
        if (prefetchedUrls.has(url)) return;
        
        // No prefetch de URLs externas, logout, delete, etc.
        if (!url || 
            url.startsWith('javascript:') || 
            url.includes('Logout') || 
            url.includes('Delete') ||
            url.startsWith('#') ||
            url.startsWith('mailto:') ||
            url.includes('data-bs-toggle')) {
            return;
        }

        // Crear link de prefetch
        const link = document.createElement('link');
        link.rel = 'prefetch';
        link.href = url;
        link.as = 'document';
        document.head.appendChild(link);
        
        prefetchedUrls.add(url);
    }

    // ============================================
    // EVENT LISTENERS
    // ============================================

    // Mostrar loader al hacer clic en enlaces
    document.addEventListener('click', function(e) {
        const link = e.target.closest('a');
        
        // No mostrar loader si hay un modal abierto
        if (document.body.classList.contains('modal-open')) {
            return;
        }
        
        if (link && 
            link.href && 
            !link.href.startsWith('javascript:') &&
            !link.target &&
            !link.hasAttribute('download') &&
            !link.classList.contains('no-loader') &&
            !link.hasAttribute('data-bs-toggle')) {
            
            // No mostrar loader en links del mismo anchor
            if (link.href.split('#')[0] !== window.location.href.split('#')[0]) {
                showLoader();
            }
        }
    }, true);

    // Prefetch al pasar el mouse sobre enlaces
    document.addEventListener('mouseover', function(e) {
        const link = e.target.closest('a');
        
        if (link && link.href) {
            if (prefetchTimer) clearTimeout(prefetchTimer);
            
            prefetchTimer = setTimeout(() => {
                prefetchPage(link.href);
            }, config.prefetchDelay);
        }
    }, true);

    // Limpiar timer de prefetch
    document.addEventListener('mouseout', function(e) {
        const link = e.target.closest('a');
        
        if (link && prefetchTimer) {
            clearTimeout(prefetchTimer);
            prefetchTimer = null;
        }
    }, true);

    // Ocultar loader cuando la página cargue
    window.addEventListener('load', hideLoader);
    
    // Ocultar loader si hay error
    window.addEventListener('error', hideLoader, true);

    // Ocultar loader en pageshow (back/forward cache)
    window.addEventListener('pageshow', function(event) {
        if (event.persisted) {
            hideLoader();
        }
    });

    // ============================================
    // OPTIMIZACIÓN DE FORMULARIOS
    // ============================================

    document.addEventListener('submit', function(e) {
        const form = e.target;
        
        // No mostrar loader en formularios con data-no-loader
        if (!form.hasAttribute('data-no-loader')) {
            showLoader();
        }
    }, true);
    
    // No mostrar loader en botones que abren modales
    document.addEventListener('click', function(e) {
        const button = e.target.closest('button[data-bs-toggle="modal"]');
        if (button) {
            // Prevenir que se muestre el loader
            e.stopPropagation();
        }
    }, true);

    // ============================================
    // OPTIMIZACIÓN DE RECURSOS
    // ============================================

    // Lazy loading de imágenes
    if ('loading' in HTMLImageElement.prototype) {
        const images = document.querySelectorAll('img[data-src]');
        images.forEach(img => {
            img.src = img.dataset.src;
            img.removeAttribute('data-src');
        });
    } else {
        // Fallback para navegadores sin soporte
        const script = document.createElement('script');
        script.src = 'https://cdn.jsdelivr.net/npm/vanilla-lazyload@17.8.3/dist/lazyload.min.js';
        document.body.appendChild(script);
    }

    // ============================================
    // PRECARGA DE RECURSOS CRÍTICOS
    // ============================================

    // Precargar CSS crítico
    const criticalLinks = [
        '/assets/css/style.css',
        '/assets/plugins/bootstrap/css/bootstrap.min.css'
    ];

    criticalLinks.forEach(href => {
        const link = document.createElement('link');
        link.rel = 'preload';
        link.href = href;
        link.as = 'style';
        document.head.appendChild(link);
    });

    // ============================================
    // OPTIMIZACIÓN DE DATATABLE
    // ============================================

    // Deferrender para DataTables (mejora performance)
    if (typeof $.fn.DataTable !== 'undefined') {
        $.fn.dataTable.ext.pager.numbers_length = 5; // Menos botones de paginación
        
        // Configuración por defecto optimizada
        $.extend(true, $.fn.dataTable.defaults, {
            deferRender: true,
            processing: false, // Desactivar mensaje de procesamiento
            language: {
                processing: ''
            }
        });
    }

    // ============================================
    // LOGGING (solo en desarrollo)
    // ============================================

    if (window.location.hostname === 'localhost') {
        console.log('✅ Page loader optimizations loaded');
        console.log(`⚡ Prefetch delay: ${config.prefetchDelay}ms`);
        console.log(`⚡ Loader delay: ${config.loaderDelay}ms`);
    }

})();
