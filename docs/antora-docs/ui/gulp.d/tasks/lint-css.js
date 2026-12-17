'use strict'

const stylelint = require('stylelint')

module.exports = (files) => (done) =>
  stylelint
    .lint({ files, formatter: 'string' })
    .then(({ errored, output }) => {
      if (output) console.log(output)
      done(errored ? new Error('stylelint found errors') : null)
    })
    .catch(done)
