# PeachtreeBus.DatabaseSharing

## About
PeachtreeBus is library for creating applications that utilize a message bus architecture.
PeachtreeBus.DatabaseSharing contains code that enables sharing a database connection (and its related transaction)
between scopes without the code that utilizes it having to be explicitly scope-aware. It also provides interfaces that map to the System.Data.DbConnection and System.Data.DbTransaction as those abstract classes are not always unit testing friendly.

**Note:** It is unlikely that
you need to reference this package directly, unless you are registering the library with a dependency injection
provider manually. This package will be referenced indirectly though PeachtreeBus.Core.

## Project Website
https://github.com/wleader/PeachtreeBus

See the example code in our repo at:
https://github.com/wleader/PeachtreeBus/tree/master/Examples