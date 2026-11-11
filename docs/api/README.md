# API

Product routes under `/api/v1/` are added in a later phase, with generated OpenAPI.

The API project in this phase is a host. It registers the PostgreSQL context when `ConnectionStrings:Default` is set. It does not map product endpoints, so a request to `/` answers with 404.
