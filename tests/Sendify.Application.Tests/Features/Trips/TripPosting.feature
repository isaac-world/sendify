Feature: Trip posting

  Scenario: Valid trip is posted as active
    Given a registered traveler
    When the traveler posts a trip from "Tbilisi", "GE" to "Istanbul", "TR" on "2026-12-15" accepting "Documents" up to 5 kg at 20 AZN via "WhatsApp"
    Then the trip is stored with status "Active"

  Scenario: Missing required fields are rejected
    Given a registered traveler
    When the traveler posts a trip with required fields missing
    Then the trip is rejected with validation errors
      | code                            |
      | trip.from_city_required         |
      | trip.to_city_required           |
      | trip.from_country_required      |
      | trip.to_country_required        |
      | trip.travel_date_required       |
      | trip.parcel_types_required      |
      | trip.weight_required            |
      | trip.contact_channels_required  |

  Scenario: Travel date in the past is rejected
    Given a registered traveler
    When the traveler posts a trip from "Tbilisi", "GE" to "Istanbul", "TR" on "2026-01-01" accepting "Documents" up to 5 kg at 20 AZN via "WhatsApp"
    Then the trip is rejected with code "trip.travel_date_in_past"

  Scenario: City names are normalised on save
    Given a registered traveler
    When the traveler posts a trip from "  bakı  ", "AZ" to "  gəncə  ", "AZ" on "2026-12-15" accepting "Documents" up to 5 kg at 20 AZN via "WhatsApp"
    Then the stored departure city is "Bakı"
    And the stored destination city is "Gəncə"
