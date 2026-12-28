# Entity relationship diagram

The initial migration `20261111155411_InitialCreate` creates these tables. `20261228191918_AddUserTelegramUserId` adds the optional Telegram user id. Both live in `src/Sendify.Infrastructure/Persistence/Migrations/`.

`USER.phoneNumber` is the encrypted E.164 value. A one-way hash is not enough, because OTP delivery and contact deeplinks need the real number. The UI shows only the last 4 digits.

City columns use the PostgreSQL collation `az-Latn-AZ-x-icu`. Names are trimmed, internal whitespace is collapsed, and title case is applied with the `az-AZ` culture before they are stored. `fromCitySearchKey` and `toCitySearchKey` are the NFD form with diacritics removed. They exist for a later fuzzy fallback. Matching resolves an alias to its canonical name and then compares. A name that is not in `CITY_ALIAS` stays as its normalised text.

Dates that are an instant (`createdAt`, `occurredAt`) are stored in UTC (`timestamptz`). A travel date and a deadline are calendar dates. Money is `decimal(18,2)` plus an ISO 4217 code. The API does not format currency and does not convert it.

```mermaid
erDiagram
    USER {
        uuid id PK
        string phoneNumber "Encrypted E.164 value"
        string displayName
        string email "Optional"
        string locale "BCP 47 locale"
        string timeZone "Default Asia/Baku"
        long telegramUserId "Optional. Unique when present"
        datetime createdAt
    }
    TRIP {
        uuid id PK
        uuid travelerId FK
        string fromCity "Normalised departure city"
        string toCity "Normalised destination city"
        string fromCitySearchKey
        string toCitySearchKey
        date travelDate
        string acceptedParcelTypes "Set of ParcelType values"
        decimal maxWeightKg
        decimal price "Empty when the price is negotiable"
        string currency "ISO 4217 code"
        boolean priceNegotiable
        string contactChannels "Set of ContactChannel values"
        string notes
        string status "Active, Occupied, or Cancelled"
        datetime expiresAt "UTC. The status is not changed when this passes"
        datetime createdAt
    }
    SEND_REQUEST {
        uuid id PK
        uuid senderId FK
        string fromCity "Normalised origin city"
        string toCity "Normalised destination city"
        string fromCitySearchKey
        string toCitySearchKey
        date deadline
        string parcelType
        decimal weightKg
        decimal lengthCm "Optional"
        decimal widthCm "Optional"
        decimal heightCm "Optional"
        string notes
        string status "Open, Matched, or Closed"
        datetime createdAt
    }
    CONTACT_EVENT {
        uuid id PK
        uuid senderId FK
        uuid travelerId FK
        uuid tripId FK
        uuid sendRequestId FK
        string channel
        datetime occurredAt
    }
    CITY_ALIAS {
        uuid id PK
        string canonical
        string alias UK
    }
    OTP_CHALLENGE {
        uuid id PK
        string phoneCiphertext "Encrypted E.164 value"
        datetime expiresAt "5 minutes after createdAt"
        int attemptCount
        boolean isConsumed
        datetime createdAt
    }
    REFRESH_TOKEN {
        uuid id PK
        uuid userId FK
        string tokenHash "SHA-256 of the raw token"
        datetime expiresAt "30 days after createdAt"
        datetime revokedAt
        datetime createdAt
    }

    USER ||--o{ TRIP : "posts as traveler"
    USER ||--o{ SEND_REQUEST : "posts as sender"
    USER ||--o{ REFRESH_TOKEN : "holds a session"
    USER ||--o{ CONTACT_EVENT : "initiates as sender"
    USER ||--o{ CONTACT_EVENT : "is contacted as traveler"
    TRIP ||--o{ CONTACT_EVENT : "is contacted about"
    SEND_REQUEST ||--o{ CONTACT_EVENT : "is contacted about"
```

`CITY_ALIAS` is not a foreign key from `TRIP` or `SEND_REQUEST`. Matching resolves both city strings through this table and then compares the canonical names. `alias` is unique. The first rows are:

| Canonical | Alias |
| --- | --- |
| Bakı | Baku |
| Bakı | Баку |
| Gəncə | Ganja |
| Gəncə | Gence |
| Sumqayıt | Sumgait |
| Lənkəran | Lankaran |
| Naxçıvan | Nakhchivan |

Parcel types are Documents, Electronics, Clothing, Food, and Fragile. Contact channels are SMS, Call, WhatsApp, Telegram, and Email.

`OTP_CHALLENGE` has no user foreign key. A code is stored before the user exists. Lookup uses the phone HMAC. `REFRESH_TOKEN.user_id` references `USER`.

`TRIP.status` is `Active`, `Occupied`, or `Cancelled`. `expires_at` is 24 hours after the travel date ends in `Asia/Baku`, stored in UTC. An expired trip can still be `Active`. Match listings and contact skip it. `SEND_REQUEST.status` is `Open`, `Matched`, or `Closed`. A request matches only while it is `Open`. The database allows `Matched`. No use case calls `MarkMatched` today. The HTTP status change accepts `Closed`.

Identifiers are UUIDs. They are not sequential integers.
