window.editorJs = {
    executeCommand: function (command, value = null) {
        document.execCommand(command, false, value);
    },
    getHtml: function (element) {
        return element ? element.innerHTML : "";
    },
    setHtml: function (element, html) {
        if (element) {
            element.innerHTML = html;
        }
    },
    getMarkdown: function (element) {
        if (!element) return "";
        let html = element.innerHTML;
        // Basic HTML to Markdown conversion
        let md = html
            .replace(/<b>(.*?)<\/b>/gi, '**$1**')
            .replace(/<strong>(.*?)<\/strong>/gi, '**$1**')
            .replace(/<i>(.*?)<\/i>/gi, '_$1_')
            .replace(/<em>(.*?)<\/em>/gi, '_$1_')
            .replace(/<h1>(.*?)<\/h1>/gi, '# $1\n')
            .replace(/<h2>(.*?)<\/h2>/gi, '## $1\n')
            .replace(/<h3>(.*?)<\/h3>/gi, '### $1\n')
            .replace(/<ul>(.*?)<\/ul>/gi, (m, c) => c.replace(/<li>(.*?)<\/li>/gi, '- $1\n') + '\n')
            .replace(/<ol>(.*?)<\/ol>/gi, (m, c) => {
                let i = 1;
                return c.replace(/<li>(.*?)<\/li>/gi, () => `${i++}. $1\n`) + '\n';
            })
            .replace(/<a href="(.*?)">(.*?)<\/a>/gi, '[$2]($1)')
            .replace(/<span.*?>(.*?)<\/span>/gi, '$1') // Strip spans
            .replace(/<br>/gi, '\n')
            .replace(/<div>(.*?)<\/div>/gi, '\n$1')
            .replace(/<p>(.*?)<\/p>/gi, '\n$1\n');

        // Final pass to strip any remaining HTML tags for safety
        md = md.replace(/<[^>]*>?/gm, '');
        return md.replace(/\n{3,}/g, '\n\n').trim();
    },
    insertText: function (element, textBefore, textAfter) {
        // Keeping this for backward compatibility if needed, but updated for rich editor
        if (!element) return "";

        const selection = window.getSelection();
        if (!selection.rangeCount) return "";

        const range = selection.getRangeAt(0);
        const selectedText = range.toString();

        const newText = textBefore + selectedText + textAfter;
        document.execCommand("insertHTML", false, newText);

        return element.innerHTML;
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
