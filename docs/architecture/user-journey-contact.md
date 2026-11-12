# User journey: sender contacts traveler

The sender starts from a matching trip. Sendify shows the traveler's contact channels, records the choice, and opens the native app or protocol for that channel. The conversation continues outside Sendify.

The phone number inside phone-based links is the decrypted E.164 value. The screen shows only the last 4 digits. The contact event stores the sender, the traveler, the trip, the send request, the channel, and the time. It does not add personal data beyond what those records already hold.

```mermaid
sequenceDiagram
    actor Sender
    participant Web as Web app
    participant API as API
    participant DB as PostgreSQL
    participant Channel as Contact channel app

    Sender->>Web: Open the sender dashboard
    Web->>API: Request matches for the open send request
    API->>DB: Load trips that satisfy all seven matching rules and are not past expires_at
    DB-->>API: Matching trips
    API-->>Web: Trip cards
    Web-->>Sender: Show the matching trips
    Sender->>Web: Click Contact on a trip
    Web->>API: Read the traveler contact channels for that trip
    API->>DB: Load the channels stored on the trip
    DB-->>API: SMS, Call, WhatsApp, Telegram, Email
    API-->>Web: Channel list
    Web-->>Sender: Show the channel sheet
    Sender->>Web: Choose a channel
    Web->>API: Record the contact
    API->>DB: Insert the ContactEvent
    DB-->>API: Stored
    API-->>Web: Deeplink for the chosen channel
    Web->>Channel: Open the deeplink
    Channel-->>Sender: The conversation continues outside Sendify
```

| Channel | Deeplink |
| --- | --- |
| SMS | `sms:+E164` |
| Call | `tel:+E164` |
| WhatsApp | `https://wa.me/{digits}` |
| Telegram | `https://t.me/+{digits}` |
| Email | `mailto:{address}` |

`{digits}` is the E.164 value without the leading `+`. Telegram uses the phone link. The profile has no username. These strings are built in `ContactLinks`.

The traveler dashboard uses the same matching rules when it lists send requests. The contact action in this journey is started by the sender.
