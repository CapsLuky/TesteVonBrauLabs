# Portal styles

The Angular build runs Tailwind CSS 4 through @tailwindcss/postcss in .postcssrc.json. src/styles.css imports Tailwind and local fonts, references bundled icon masks and defines the responsive layouts. The production build loads a same-origin stylesheet synchronously for compatibility with Nginx content security policy.
