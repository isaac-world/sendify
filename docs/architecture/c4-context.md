# System context

Sendify matches a person who needs to send a parcel with a person who is already traveling and has spare carrying capacity. One account can act as a sender and as a traveler at the same time. The product does not take payment and does not move the parcel. After a match, the sender continues the conversation in an existing contact app.

The OTP provider is still an open choice. The diagram shows the responsibility, not a vendor.

```mermaid
C4Context
title System context for Sendify

Person(sender, "Sender", "Posts a send request, views matching trips, and chooses a contact channel")
Person(traveler, "Traveler", "Posts a trip with spare capacity and views matching send requests")

System(sendify, "Sendify", "Matches trips with send requests and hands contact off to an existing channel")

System_Ext(otp, "OTP SMS provider", "Delivers one-time codes. The provider is not chosen yet.")
System_Ext(phone, "Phone app", "Call and SMS contact links")
System_Ext(whatsapp, "WhatsApp", "Contact channel")
System_Ext(telegram, "Telegram", "Contact channel. A later phase also hosts the Sendify bot here.")
System_Ext(email, "Email app", "Contact channel")

Rel(sender, sendify, "Posts send requests and opens a matching trip")
Rel(traveler, sendify, "Posts trips and reviews matching send requests")
Rel(sendify, otp, "Requests a one-time code")
Rel(otp, sender, "Delivers the code by SMS")
Rel(otp, traveler, "Delivers the code by SMS")
Rel(sender, phone, "Opens a tel or sms link")
Rel(sender, whatsapp, "Opens a WhatsApp link")
Rel(sender, telegram, "Opens a Telegram link")
Rel(sender, email, "Opens a mailto link")
Rel(traveler, phone, "Receives the conversation outside Sendify")
Rel(traveler, whatsapp, "Receives the conversation outside Sendify")
Rel(traveler, telegram, "Receives the conversation outside Sendify")
Rel(traveler, email, "Receives the conversation outside Sendify")
```

The same person can appear as both Sender and Traveler. Sendify stores that as one user.

Contact apps are outside the system. Sendify builds the deeplink and records that a contact happened. It does not proxy the message.
