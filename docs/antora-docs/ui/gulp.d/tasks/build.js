'use strict'

const autoprefixer = require('autoprefixer')
const concat = require('gulp-concat')
const cssnano = require('cssnano')
const esbuild = require('esbuild')
const fs = require('fs')
const { promises: fsp } = fs
const merge = require('merge-stream')
const ospath = require('path')
const path = ospath.posix
const postcss = require('gulp-postcss')
const postcssCalc = require('postcss-calc')
const postcssImport = require('postcss-import')
const postcssUrl = require('postcss-url')
const postcssVar = require('postcss-custom-properties')
const { Readable, Transform } = require('stream')
const map = (transform) => new Transform({ objectMode: true, transform })
// NOTE vinyl-fs 4 returns streamx streams, which merge-stream cannot combine unless wrapped
const nodeSrc = (glob, opts) => Readable.from(vfs.src(glob, opts))
const replace = require('gulp-replace')
const sharp = require('sharp')
const through = () => map((file, enc, next) => next(null, file))
const uglify = require('gulp-uglify')
const vfs = require('vinyl-fs')
const { execFileSync } = require('child_process')

// NOTE the package maps ./source-toolbox only in its "browser" field, which esbuild ignores when "exports" is set
const browserSubpathAliases = {
  name: 'browser-subpath-aliases',
  setup (build) {
    build.onResolve({ filter: /^@springio\/asciidoctor-extensions\/source-toolbox$/ }, () => ({
      path: ospath.join(
        ospath.dirname(require.resolve('@springio/asciidoctor-extensions')),
        '..',
        'browser',
        'js',
        'source-toolbox.js'
      ),
    }))
  },
}

function gitVersion () {
  const git = (...args) => execFileSync('git', args, { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }).trim()
  try {
    return git('describe', '--exact-match', '--tags', 'HEAD')
  } catch {
    return git('rev-parse', 'HEAD')
  }
}

module.exports = (src, dest, preview) => () => {
  const opts = { base: src, cwd: src, encoding: false }
  const sourcemaps = preview || process.env.SOURCEMAPS === 'true'
  const postcssPlugins = [
    postcssImport,
    (css, { messages, opts: { file } }) =>
      Promise.all(
        messages
          .reduce((accum, { file: depPath, type }) => (type === 'dependency' ? accum.concat(depPath) : accum), [])
          .map((importedPath) => fsp.stat(importedPath).then(({ mtime }) => mtime))
      ).then((mtimes) => {
        const newestMtime = mtimes.reduce((max, curr) => (!max || curr > max ? curr : max), file.stat.mtime)
        if (newestMtime > file.stat.mtime) file.stat.mtimeMs = +(file.stat.mtime = newestMtime)
      }),
    postcssUrl([
      {
        filter: /^src\/css\/[~][^/]*(?:font|face)[^/]*\/.*\/files\/.+[.](?:ttf|woff2?)$/,
        url: (asset) => {
          const relpath = asset.pathname.substr(1)
          const abspath = require.resolve(relpath)
          const basename = ospath.basename(abspath)
          const destpath = ospath.join(dest, 'font', basename)
          if (!fs.existsSync(destpath)) fs.cpSync(abspath, destpath, { recursive: true })
          return path.join('..', 'font', basename)
        },
      },
    ]),
    // NOTE importFrom is for supplemental CSS files
    postcssVar({ disableDeprecationNotice: true, importFrom: path.join(src, 'css', 'vars.css'), preserve: true }),
    preview ? postcssCalc : () => {},
    autoprefixer,
    preview
      ? () => {}
      : (css, result) =>
          cssnano()
            .process(css, result.opts)
            .then(() => postcssPseudoElementFixer(css, result)),
  ]

  return merge(
    vfs
      .src('js/+([0-9])-*.js', { ...opts, read: false, sourcemaps })
      .pipe(bundle(opts))
      .pipe(uglify({ output: { comments: /^! / } }))
      // NOTE concat already uses stat from newest combined file
      .pipe(concat('js/site.js')),
    vfs
      .src('js/vendor/*([^.])?(.bundle).js', { ...opts, read: false })
      .pipe(bundle(opts))
      .pipe(uglify({ output: { comments: /^! / } })),
    vfs
      .src('js/vendor/*.min.js', opts)
      .pipe(map((file, enc, next) => next(null, Object.assign(file, { extname: '' }, { extname: '.js' })))),
    // NOTE use the next line to bundle a JavaScript library that cannot be browserified, like jQuery
    //vfs.src(require.resolve('<package-name-or-require-path>'), opts).pipe(concat('js/vendor/<library-name>.js')),
    vfs
      .src(['css/site.css', 'css/vendor/*.css'], { ...opts, sourcemaps })
      .pipe(postcss((file) => ({ plugins: postcssPlugins, options: { file } }))),
    nodeSrc('font/*.{ttf,woff*(2)}', opts),
    vfs.src('img/**/*.{gif,ico,jpg,png,svg}', opts).pipe(preview ? through() : minifyImages()),
    nodeSrc('helpers/*.js', opts),
    nodeSrc('layouts/*.hbs', opts),
    vfs.src('partials/*.hbs', opts).pipe(replace('@@antora-ui-version', gitVersion()))
  ).pipe(vfs.dest(dest, { sourcemaps: sourcemaps && '.' }))
}

function minifyImages () {
  return map((file, enc, next) => {
    if (!file.isBuffer()) return next(null, file)
    // NOTE only lossless PNG and SVG are recompressed; other formats pass through unchanged
    const minified = file.extname === '.svg'
      ? minifySvg(file.contents.toString()).then((svg) => Buffer.from(svg))
      : file.extname === '.png'
        ? sharp(file.contents).png({ compressionLevel: 9, effort: 10 }).toBuffer()
        : Promise.resolve(file.contents)
    minified.then((contents) => {
      if (contents.length < file.contents.length) file.contents = contents
      next(null, file)
    }, next)
  })
}

// NOTE svgo 4 is ESM-only, so it has to be loaded with a dynamic import
function minifySvg (svg) {
  return import('svgo').then(({ optimize }) =>
    optimize(svg, {
      plugins: [
        {
          name: 'preset-default',
          params: {
            overrides: { cleanupIds: { preservePrefixes: ['icon-', 'view-'] }, removeDesc: false },
          },
        },
      ],
    }).data
  )
}

function bundle ({ base: basedir, ext: bundleExt = '.bundle.js' }) {
  return map((file, enc, next) => {
    if (bundleExt && file.relative.endsWith(bundleExt)) {
      const bundlePath = file.path
      const absBase = ospath.resolve(basedir)
      esbuild
        .build({
          entryPoints: [bundlePath],
          absWorkingDir: absBase,
          bundle: true,
          write: false,
          metafile: true,
          format: 'iife',
          platform: 'browser',
          mainFields: ['browser', 'main'],
          plugins: [browserSubpathAliases],
          logLevel: 'silent',
        })
        .then(({ outputFiles, metafile }) =>
          Promise.all(
            Object.keys(metafile.inputs)
              .map((input) => ospath.resolve(absBase, input))
              .filter((bundledPath) => bundledPath !== bundlePath)
              .map((bundledPath) => fsp.stat(bundledPath).then(({ mtime }) => mtime))
          ).then((mtimes) => {
            const newestMtime = mtimes.reduce((max, curr) => (curr > max ? curr : max), file.stat.mtime)
            if (newestMtime > file.stat.mtime) file.stat.mtimeMs = +(file.stat.mtime = newestMtime)
            file.contents = Buffer.from(outputFiles[0].text)
            next(null, Object.assign(file, { path: file.path.slice(0, file.path.length - 10) + '.js' }))
          })
        )
        .catch(next)
      return
    }
    fsp.readFile(file.path, 'UTF-8').then((contents) => {
      next(null, Object.assign(file, { contents: Buffer.from(contents) }))
    })
  })
}

function postcssPseudoElementFixer (css, result) {
  css.walkRules(/(?:^|[^:]):(?:before|after)/, (rule) => {
    rule.selector = rule.selectors.map((it) => it.replace(/(^|[^:]):(before|after)$/, '$1::$2')).join(',')
  })
}
