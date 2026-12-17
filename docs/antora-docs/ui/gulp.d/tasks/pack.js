'use strict'

const fs = require('fs')
const path = require('path')
const { Writable } = require('stream')
const vfs = require('vinyl-fs')
const yazl = require('yazl')

module.exports = (src, dest, bundleName, onFinish) => () =>
  new Promise((resolve, reject) => {
    const bundlePath = path.resolve(dest, `${bundleName}-bundle.zip`)
    const zipFile = new yazl.ZipFile()
    fs.mkdirSync(path.dirname(bundlePath), { recursive: true })
    const output = fs.createWriteStream(bundlePath).on('error', reject).on('close', () => {
      if (onFinish) onFinish(bundlePath)
      resolve()
    })
    zipFile.outputStream.on('error', reject).pipe(output)
    vfs
      .src('**/*', { base: src, cwd: src, encoding: false })
      .on('error', reject)
      .pipe(
        new Writable({
          objectMode: true,
          write (file, enc, next) {
            const name = file.relative.split(path.sep).join('/')
            const options = { mtime: file.stat.mtime, mode: file.stat.mode }
            if (file.isDirectory()) zipFile.addEmptyDirectory(name, options)
            else if (file.isStream()) zipFile.addReadStream(file.contents, name, options)
            else zipFile.addBuffer(file.contents, name, options)
            next()
          },
          final (done) {
            zipFile.end()
            done()
          },
        })
      )
  })
