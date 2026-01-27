window.editorJs = {
    insertText: function (element, textBefore, textAfter) {
        if (!element) return "";

        const start = element.selectionStart;
        const end = element.selectionEnd;
        const value = element.value;
        const selection = value.substring(start, end);

        const before = value.substring(0, start);
        const after = value.substring(end);

        // If something is selected, wrap it. Otherwise just insert tags.
        element.value = before + textBefore + selection + textAfter + after;

        // Restore focus and selection
        element.focus();
        const newPos = start + textBefore.length + selection.length;
        element.setSelectionRange(newPos, newPos);

        return element.value;
    },
    downloadPdf: function (htmlContent, fileName) {
        console.log('PDF Export started for:', fileName, 'HTML Length:', htmlContent.length);

        if (!htmlContent || htmlContent.length < 10) {
            console.error('PDF Export: htmlContent is missing or too short.');
            return;
        }

        // Create container with absolute positioning but way off-screen
        // This ensures the browser RENDERER treats it as visible for capture (unlike display:none or opacity:0)
        const container = document.createElement('div');
        container.id = 'pdf-export-container';
        container.style.position = 'absolute';
        container.style.top = '-9999px';
        container.style.left = '-9999px';
        container.style.width = '800px';
        container.style.backgroundColor = 'white';
        container.style.color = 'black';
        container.style.overflow = 'visible';
        container.innerHTML = htmlContent;
        document.body.appendChild(container);

        const opt = {
            margin: 0.5,
            filename: fileName,
            image: { type: 'jpeg', quality: 0.98 },
            html2canvas: {
                scale: 2,
                useCORS: true,
                logging: true,
                width: 800,
                windowWidth: 800,
                scrollX: 0,
                scrollY: 0
            },
            jsPDF: { unit: 'in', format: 'letter', orientation: 'portrait' },
            pagebreak: { mode: ['avoid-all', 'css', 'legacy'] }
        };

        // Use a small delay just to be absolutely sure the DOM has updated
        setTimeout(() => {
            html2pdf().set(opt).from(container).toPdf().get('pdf').save().then(() => {
                console.log('PDF Export successful');
                document.body.removeChild(container);
            }).catch(err => {
                console.error('PDF Export Error:', err);
                if (document.body.contains(container)) {
                    document.body.removeChild(container);
                }
            });
        }, 100);
    },
    downloadFile: function (fileName, contentType, content) {
        // Create a blob from the content (base64)
        const byteCharacters = atob(content);
        const byteNumbers = new Array(byteCharacters.length);
        for (let i = 0; i < byteCharacters.length; i++) {
            byteNumbers[i] = byteCharacters.charCodeAt(i);
        }
        const byteArray = new Uint8Array(byteNumbers);
        const blob = new Blob([byteArray], { type: contentType });

        // Create a link and trigger click
        const link = document.createElement('a');
        link.href = window.URL.createObjectURL(blob);
        link.download = fileName;
        link.click();
        window.URL.revokeObjectURL(link.href);
    }
};
