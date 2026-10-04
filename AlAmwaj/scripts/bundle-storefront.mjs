import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { minify } from 'terser';

const __filename = fileURLToPath(import.meta.url);
const __dirname = path.dirname(__filename);
const projectRoot = path.resolve(__dirname, '..');

const inputFiles = [
    'wwwroot/js/page-loader.js',
    'wwwroot/js/components/cart-state.js',
    'wwwroot/js/components/cart-ui.js',
    'wwwroot/js/cart.js',
    'wwwroot/js/wishlist.js',
    'wwwroot/js/components/product-card.js'
];

const unminifiedOutput = path.join(projectRoot, 'wwwroot/js/storefront.bundle.js');
const minifiedOutput = path.join(projectRoot, 'wwwroot/js/storefront.bundle.min.js');

async function bundle() {
    console.log('⚡ Bundling Al-Amwaj Storefront Scripts...');
    
    let combinedContent = '/**\n * Al-Amwaj Marine Storefront — Consolidated Client Bundle\n * Includes: page-loader, cart-state, cart-ui, cart, wishlist, product-card\n */\n\n';

    for (const relPath of inputFiles) {
        const fullPath = path.join(projectRoot, relPath);
        if (!fs.existsSync(fullPath)) {
            throw new Error(`Required bundle script not found: ${fullPath}`);
        }
        const fileContent = fs.readFileSync(fullPath, 'utf8');
        combinedContent += `/* --- START: ${relPath} --- */\n` + fileContent.trim() + '\n;\n';
    }

    fs.writeFileSync(unminifiedOutput, combinedContent, 'utf8');
    const unminifiedBytes = Buffer.byteLength(combinedContent, 'utf8');
    console.log(`✔ Generated unminified bundle: ${unminifiedOutput} (${(unminifiedBytes / 1024).toFixed(2)} KB)`);

    console.log('⚡ Minifying bundle with Terser...');
    const minifiedResult = await minify(combinedContent, {
        compress: {
            dead_code: true,
            drop_console: false,
            drop_debugger: true,
            passes: 2
        },
        mangle: {
            toplevel: false // preserve top-level window assignments
        },
        format: {
            comments: false,
            preamble: '/* Al-Amwaj Marine Storefront Bundle v1.0 | LogiCore */'
        }
    });

    if (!minifiedResult.code) {
        throw new Error('Minification produced empty output.');
    }

    fs.writeFileSync(minifiedOutput, minifiedResult.code, 'utf8');
    const minifiedBytes = Buffer.byteLength(minifiedResult.code, 'utf8');
    const savingsPercent = (((unminifiedBytes - minifiedBytes) / unminifiedBytes) * 100).toFixed(1);

    console.log(`✔ Generated minified bundle: ${minifiedOutput} (${(minifiedBytes / 1024).toFixed(2)} KB)`);
    console.log(`🚀 Total Payload Reduction: ${savingsPercent}% savings!`);
}

bundle().catch(err => {
    console.error('❌ Bundle error:', err);
    process.exit(1);
});
