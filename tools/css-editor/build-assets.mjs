import { readdir, readFile, writeFile } from "node:fs/promises";
import path from "node:path";
import postcss from "postcss";
import discardDuplicates from "postcss-discard-duplicates";
import { transform } from "esbuild";

const webRoot = path.resolve("../../BolNews.Web/wwwroot");

async function* filesUnder(directory) {
  for (const entry of await readdir(directory, { withFileTypes: true })) {
    const fullPath = path.join(directory, entry.name);
    if (entry.isDirectory()) yield* filesUnder(fullPath);
    else yield fullPath;
  }
}

let cssCount = 0;
let jsCount = 0;
for await (const file of filesUnder(webRoot)) {
  const ext = path.extname(file).toLowerCase();
  const name = path.basename(file);
  if (name.endsWith(".min.css") || name.endsWith(".min.js")) continue;

  if (ext === ".css") {
    const source = await readFile(file, "utf8");
    const deduplicated = await postcss([discardDuplicates]).process(source, { from: file });
    const result = await transform(deduplicated.css, { loader: "css", minify: true, legalComments: "none" });
    await writeFile(file.replace(/\.css$/i, ".min.css"), result.code.trim());
    cssCount++;
  } else if (ext === ".js" && name.toLowerCase() !== "localckeditor.js") {
    const source = await readFile(file, "utf8");
    const result = await transform(source, { loader: "js", target: "es2019", minify: true, legalComments: "none" });
    await writeFile(file.replace(/\.js$/i, ".min.js"), result.code.trim());
    jsCount++;
  }
}

console.log(`Built ${cssCount} minified CSS files and ${jsCount} minified JavaScript files.`);
