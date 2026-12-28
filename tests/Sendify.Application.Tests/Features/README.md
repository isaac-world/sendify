# Reqnroll features

Reqnroll (`Reqnroll.xUnit`) reads `reqnroll.json`. `dotnet test` runs these scenarios with the other xUnit tests. They are not a separate CI job.

Feature files in this folder:

- `Auth/UserRegistration.feature`
- `Auth/TelegramSession.feature`
- `Contact/SenderInitiatesContact.feature`
- `Matching/CityAliasResolution.feature`
- `Matching/TripMatching.feature`
- `SendRequests/SendRequestPosting.feature`
- `Trips/TripPosting.feature`
- `Trips/TripStatusTransitions.feature`
