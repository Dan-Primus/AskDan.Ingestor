const fs = require("fs");
const babelParser = require("@babel/parser");

const filePath = process.argv[2];
if (!filePath) {
    console.error("Usage: node extract_ts_blocks.js <filename.ts>");
    process.exit(1);
}

const content = fs.readFileSync(filePath, "utf-8");

let parsed;
try {
    parsed = babelParser.parse(content, {
        sourceType: "module",
        plugins: ["typescript", "decorators-legacy", "classProperties"]
    });
} catch (e) {
    console.error("Parse error:", e.message);
    process.exit(1);
}

const output = [];

function extractNodes(node, parentClass = null) {
    if (!node) return;

    if (Array.isArray(node)) {
        node.forEach(n => extractNodes(n, parentClass));
    } else if (typeof node === "object") {
        if (node.type === "FunctionDeclaration" && node.id?.name) {
            output.push({
                type: "function",
                name: node.id.name,
                code: content.slice(node.start, node.end)
            });
        } else if (node.type === "ClassDeclaration" && node.id?.name) {
            const className = node.id.name;
            output.push({
                type: "class",
                name: className,
                code: content.slice(node.start, node.end)
            });

            // Extract methods inside class
            const methods = node.body?.body || [];
            for (const method of methods) {
                if (method.type === "ClassMethod" && method.key?.name) {
                    output.push({
                        type: "method",
                        name: method.key.name,
                        className: className,
                        code: content.slice(method.start, method.end)
                    });
                }
            }
        }

        for (const key of Object.keys(node)) {
            extractNodes(node[key], parentClass);
        }
    }
}

extractNodes(parsed.program.body);
console.log(JSON.stringify(output, null, 2));
