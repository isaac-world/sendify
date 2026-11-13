# Containers

The web app is v1. The API is the REST surface those clients share. The Telegram bot is a separate process in the same solution and is planned before the native apps. Android and iOS are two native codebases. They are not part of v1, and this repository does not scaffold them yet.

Local development runs PostgreSQL 16. The container boundary stays "PostgreSQL" so a later major version does not change the diagram.

```mermaid
C4Container
title Container diagram for Sendify

Person(user, "User", "One account, acting as sender, traveler, or both")

System_Boundary(platform, "Sendify") {
    Container(web, "Web app", "React, TypeScript, Vite, Tailwind", "v1 interface in the browser")
    Container(api, "API", "C#, ASP.NET Core", "Versioned REST JSON under /api/v1/")
    Container(bot, "Telegram bot", "C#, Telegram.Bot hosted service", "Registration, trips, send requests, and matches. Planned before the native apps.")
    ContainerDb(db, "Database", "PostgreSQL", "Users, trips, send requests, contact events, and city aliases")
    Container(android, "Android app", "Kotlin, Jetpack Compose", "Native app. Later phase. Not part of v1.")
    Container(ios, "iOS app", "Swift, SwiftUI", "Native app. Later phase. Not part of v1.")
}

Rel(user, web, "Uses", "HTTPS")
Rel(user, android, "Uses", "HTTPS")
Rel(user, ios, "Uses", "HTTPS")
Rel(user, bot, "Chats with", "Telegram")
Rel(web, api, "Calls", "JSON over HTTPS")
Rel(android, api, "Calls", "JSON over HTTPS")
Rel(ios, api, "Calls", "JSON over HTTPS")
Rel(bot, api, "Uses the same application layer")
Rel(api, db, "Reads and writes", "EF Core")
Rel(bot, db, "Reads and writes", "EF Core")
```

Background work on Hangfire, including a job that hides a trip, is not wired. Match listings and contact already skip a trip past `expires_at`. That check is in the application handlers. The stored trip status stays `Active` until a traveler changes it.

The native apps keep their own Kotlin and Swift models aligned with the `Sendify.Shared` contracts. They do not share UI code with the web app.
