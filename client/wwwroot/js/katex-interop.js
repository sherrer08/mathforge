window.mathforge = {
    renderLatex: (element, latex, displayMode) => {
        katex.render(latex, element, {
            displayMode: displayMode,
            throwOnError: false,
            trust: false,
        });
    },
};