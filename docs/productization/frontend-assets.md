# Frontend asset build

The readable CSS and JavaScript files under `BolNews.Web/wwwroot` are the source of truth. The Razor views load generated `.min.css` and `.min.js` files. Keep source files readable and regenerate their minified counterparts after edits.

## Build locally

From the repository root:

```sh
python3 tools/build-rtl-css.py
cd tools/css-editor
npm ci
npm run build
```

`npm run build` bundles the Publisher Settings CSS editor, removes exact duplicate CSS rules with PostCSS while preserving media-query boundaries and cascade order, and minifies local CSS and JavaScript. It skips the unused legacy `localCKEditor.js`. The release packaging script runs these steps before publishing the website.

## Publisher CSS overrides

The publisher's custom stylesheet is served dynamically from `/site-theme.css`, so it is not included in static minification. The public layout loads it after the base, generated RTL, application, and page stylesheets. This keeps rules saved in Publisher Settings able to override the CMS layout. The `?nocss` preview option still suppresses publisher CSS.

## Generated RTL files

Edit the LTR source stylesheets (`css/site.css`, `css/pages/home.css`, and `css/pages/live.css`), then run `tools/build-rtl-css.py` before minification. Do not hand-edit the generated RTL stylesheets.
