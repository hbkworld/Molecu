'use strict'

const connect = require('connect')
const connectLivereload = require('connect-livereload')
const http = require('http')
const serveIndex = require('serve-index')
const serveStatic = require('serve-static')
const tinylr = require('tiny-lr')
const { Transform } = require('stream')

const LIVERELOAD_PORT = 35729
let livereloadServer

function server ({ root, host = 'localhost', port = 8080, livereload }, onListening) {
  const app = connect()
  if (livereload) {
    livereloadServer = tinylr()
    livereloadServer.listen(LIVERELOAD_PORT, host)
    app.use(connectLivereload({ port: LIVERELOAD_PORT }))
  }
  app.use(serveStatic(root))
  app.use(serveIndex(root))
  const httpServer = http.createServer(app)
  httpServer.on('close', () => livereloadServer && livereloadServer.close())
  return httpServer.listen(port, host, () => onListening && onListening(httpServer))
}

function reload () {
  return new Transform({
    objectMode: true,
    transform: (file, enc, next) => {
      if (livereloadServer) livereloadServer.changed({ body: { files: [file.path] } })
      next(null, file)
    },
  })
}

module.exports = { reload, server }
