'use strict'

const { server } = require('../lib/connect')
const log = require('fancy-log')
const os = require('os')

const ANY_HOST = '0.0.0.0'

module.exports =
  (root, opts = {}, watch = undefined) =>
    (done) => {
      server({ ...opts, root }, (httpServer) => {
        const { address, port } = httpServer.address()
        const localIp = opts.host === ANY_HOST ? getLocalIp() : undefined
        const url = localIp ? `http://localhost:${port} and http://${localIp}:${port}` : `http://${address}:${port}`
        log(`Server started ${url}`)
        httpServer.on('close', done)
        if (watch) watch()
      })
    }

function getLocalIp () {
  for (const records of Object.values(os.networkInterfaces())) {
    for (const record of records) {
      if (!record.internal && record.family === 'IPv4') return record.address
    }
  }
  return 'localhost'
}
