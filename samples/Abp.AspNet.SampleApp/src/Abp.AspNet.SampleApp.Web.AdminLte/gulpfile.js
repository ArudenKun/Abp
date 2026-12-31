const { src, dest, series, task } = require('gulp');
const del = require('del');
const resourceMapping = require('./abp.resourcemapping.js');

process.chdir(__dirname);

const aliases = Object.entries(resourceMapping.aliases || {})
    .sort((left, right) => right[0].length - left[0].length);

function expandAliases(value) {
    let result = String(value);

    for (const [alias, target] of aliases) {
        result = result.split(alias).join(target);
    }

    return result;
}

async function clean() {
    const patterns = (resourceMapping.clean || []).map(expandAliases);
    if (patterns.length === 0) {
        return;
    }

    await del(patterns, {
        cwd: __dirname,
        force: true
    });
}

function copyMapping(source, destination) {
    return new Promise((resolve, reject) => {
        const stream = src(expandAliases(source), {
            allowEmpty: false,
            encoding: false
        });

        stream.on('error', reject);

        stream
            .pipe(dest(expandAliases(destination)))
            .on('finish', resolve)
            .on('error', reject);
    });
}

async function copy() {
    const mappings = Object.entries(resourceMapping.mappings || {});

    for (const [source, destination] of mappings) {
        await copyMapping(source, destination);
    }
}

task('clean', clean);
task('copy', copy);
task('install-libs', series(clean, copy));
task('default', series(clean, copy));
