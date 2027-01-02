# PeachtreeBus
A Message Bus Library

## What's New

### January 1st 2027

It's been a while, but its finally time for a new release, and this one is a big deal.
First off, since I know that this code is out there in use by actual business users, it needs a 1.0 release now. It's no longer pre-release. What else has changed?

#### PostgreSQL 
The biggest part of the work was bringing support for PostgreSQL as the database server. A lot of things got shuffled around and re-factored to make this happen. All the same DB tests that were in place for Microsoft SQL Server and also in place for PostgreSQL. I am very confident that things work exactly the same no matter which database you use.

#### SimpleInjector
We've dropped support for SimpleInjector. As much love as I have for SimpleInjector, the reality is that Microsoft.Extensions.DependencyInjection is becoming the de facto standard, and I don't have the time to support both. There's some weird little edge cases that make it hard have one codebase that easily works on both.

#### Package Changes
Since this update meant pulling the existing Microsoft SQL code out of PeachtreeBus.Core, that required a new package, PeachtreeBus.MsSql. 
Like wise that meant a new package for PostgreSQL, PeachtreeBus.PostgreSql.
Since I like Entity Framework Core, the existing PeachtreeBus.EntityFrameworkCore package needed to be reworked too into two new packages: PeachtreeBus.MsSql.EfCore, and PeachtreeBus.PostgreSql.EfCore. 
Honestly though the these Entity Framework Core packages are just a convenience, that shows how to declare a DbContext that works with PeachtreeBus.

#### Test Containers
The Data Access tests now make use of TestContainers (https://testcontainers.com/?language=dotnet). Which means that the tests automatically start and configure Microsoft SQL server or PostgreSQL via containers before running the tests. You'll need Podman (https://podman.io/) or another Docker API compatible container provider if you want to run these tests yourself.

#### Aspire
The Example Applications are now setup with Aspire, meaning you can for the most part, clone the repo, open it in your favorite IDE, and run PeachtreeBus.Example.AppHost and see a demo run. This too makes use of containers for the Database servers so its also making use of Podman.

#### Subscriptions
The subscriptions system has changed a good bit. Each process can now have multiple subscriptions where each subscription is a topic and a subscriber ID. Subscriber IDs are now 64 character free-form names instead of GUID only values. You can still use random values, but if you don't want to, it makes it a lot better when looking at the subscriptions table to understand what is subscribed to what. 

#### Cancellation Tokens
The Context types now have a Cancellation Token if you want to check it. Its really only set if the application is shutting down. Chances are you don't want to have any long-running message handlers anyway, as that represents a long-running database transaction, which is ++ungood. Handers ideally will finish their task quickly and return, so the DB Transaction can commit. You shouldn't need a token, but if you want one, you can get one. 

#### Fixes and reliability improvements
- Detection of Invalid headers, unknown message types, and body deserialization failures has been improved meaning it should be much less likely to end up with a stuck message in a pending queue. These conditions now result in the message failing immediately. These failures still cause the IHandleFailedQueueMessages and IHandleFailedSubscribedMessages code to run if you are using that. There just won't be any retried before it gets to that. 

Happy New Year, Friends!

### What's Old
You can also read the [Old News](WhatsOld.md) if you like.

## About

Another Message Bus? What gives? Aren't there enough already? No. 😁

Though an explanation probably would help you understand why this exists. Yes there are some other really mature message bus libraries out there, and you sure should have a look at them because they aren't bad either. The reason I created this was that there was a very specific set of features that I wanted to have. Only one of the other libraries had that exact feature set, but that library was too expensive for my personal projects, and suffers a bit from Kitchen Sink features. Yeah, when you are making a commercial software package you want it to be useful to a wide audience so that you have the most chances to sell your product. That's both good and bad. It's good because it means the software is really useful, but it's bad because the software ends up getting a lot of features that aren't really useful to everyone. For example, if you want to be able to use different message transports, you end up writing a lot of code to make it possible for different users to use different message transports. Except most users only ever use one, so all other transports are unneeded. Adding to that, all the middle-ware code to support that swapping is ultimately not useful either. I ramble.

I wanted a message bus that has the following features:
* SQL Server Message Transport
* SimpleInjector Friendly (I'm a fan.)
* Interface patterns that were simple to understand and promote unit testable code.
* Respects that the application owns the DI Container.
* Sagas!
* Publish and Subscribe!
* A Simple way to send a message from "send only" code such as ASP.NET Core.


## SQL Transport
A lot of message buses shy away from SQL server as a transport method. It does sorta make sense in a lot of scenarios. If you are exchanging message with an unknown system you don't really want them to have access to queue tables. In this case it's totally appropriate to pass the message through some kind of independent messaging system. Indeed, if that's what I was doing then I certainly would want to do that. In the kind of message bus based software I typically work on, the vast majority of what goes on is the system sending messages to itself. When that is the case, It's not a huge risk for two processes that are already sharing the same database to use that database for the message transport. If you are installing my application do you want to have a database server and a messaging service just so the application can talk to itself, or would you rather have just the database server? Eliminating the need for a messaging service reduces the deployment complexity of the application so that's a good thing. Of course this doesn't completely eliminate the ability to communicate with other messaging services. If you really had to send a message out of the system itself, you could always build in a broker that takes a message from the Database, forwards the message onto some other message queue service. And likewise if you need to receive messages from some other queue service, a broker could read that other service, deduplicate, and insert the message into the database. 

But there is another piece of magic going on here when using SQL for the message transport: Exactly-Once processing of messages is much easier. Reading a message from the database, performing application logic on the database, delivery of new messages, and completion of the message is contained entirely in the database transaction. All of that gets combined into an all-or-nothing operation. This greatly simplifies the application code in that most cases you don't need to check if a message was processed previously or if it partially succeeded. You don't need to work out if the application data is in some unknown state. The message completed entirely or not at all. This greatly reduces the complexity of error recovery. For this reason, I find SQL transport to be an extremely compelling option.

Another great thing about SQL for the message transport, is that the messages get included in database backups and redundancy. If you are using SQL Always On, then you get the reliability and recovery that Always On offers automatically on the messages. I think this is just fantastic and much easier that trying to set up replication or quorum systems that other messaging platforms need for that level of reliability.

## Dependency Injection / Inversion Of Control
You'd think by now this would be something more libraries get right these days, but we are still very much dealing with walled garden mentality, where libraries are built to hide things and "keep you out of trouble". I find that to be a fool's errand. Why? Every time you go out of your way to hide internals of things you end up cutting off access to things that people actually want to do. Then you end up adding in inscrutable APIs with method names like .ReplaceSomeInternalThingInLibrary().... This makes me sad. I don't want to see or write lots of code where you have to build options objects and override some bizarre builder class that probably doesn't even let you customize the thing you want. At the end of the day it's way simpler for me to not write that junk, and it's way simpler for you to just register something else in the container. That's how it's supposed to work isn't it? So yeah, PeachtreeBus has almost nothing to configure. There are some helpers to populate the DI container, but you could totally do it all yourself. 

But yeah, a library really shouldn't be trying to tell you want container to use, or to pick one for you, or make you jump through hoops to replace the container it uses. That's just a great way to get all wrapped up in DI Hell where different libraries use different containers that initialize at different times... bleh.

***

So yeah, I wanted a message bus library that wasn't everything to everyone, that used SQL Transport and used familiar testable patterns, respected my container, and was something I could afford for personal projects... I wasn't finding that, so I had to make one. 😁

***

Project Logo by [LilyFie](https://lilyfie.com/)
