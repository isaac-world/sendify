Feature: Send request posting

  Scenario: Valid send request is posted as open
    Given a registered sender
    When the sender posts a request from "Tbilisi", "GE" to "Istanbul", "TR" by "2026-12-20" for "Documents" weighing 2 kg
    Then the send request is stored with status "Open"

  Scenario: Missing required fields are rejected
    Given a registered sender
    When the sender posts a request with required fields missing
    Then the send request is rejected with validation errors
      | code                               |
      | send_request.from_city_required    |
      | send_request.to_city_required      |
      | send_request.from_country_required |
      | send_request.to_country_required   |
      | send_request.deadline_required     |
      | send_request.parcel_type_required  |
      | send_request.weight_required       |

  Scenario: Deadline in the past is rejected
    Given a registered sender
    When the sender posts a request from "Tbilisi", "GE" to "Istanbul", "TR" by "2026-01-01" for "Documents" weighing 2 kg
    Then the send request is rejected with code "send_request.deadline_in_past"

  Scenario: City names are normalised on save
    Given a registered sender
    When the sender posts a request from "  bakı  ", "AZ" to "  gəncə  ", "AZ" by "2026-12-20" for "Documents" weighing 2 kg
    Then the stored origin city is "Bakı"
    And the stored destination city is "Gəncə"
