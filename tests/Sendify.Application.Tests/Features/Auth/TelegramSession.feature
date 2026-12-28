Feature: Telegram Mini App session bridge

  Scenario: Linked Telegram user receives a Sendify session
    Given a user is already registered with phone "+994501234567"
    And that user is linked to Telegram user 279058397
    When the Mini App presents verified initData for Telegram user 279058397
    Then a Sendify session is issued for that user

  Scenario: Unlinked Telegram user is not signed in
    When the Mini App presents verified initData for Telegram user 279058397
    Then the Telegram session is unlinked
    And no user is created

  Scenario: Tampered initData is rejected
    When the Mini App presents tampered initData for Telegram user 279058397
    Then the Telegram request is rejected with code "telegram.init_data_invalid"

  Scenario: Phone OTP links a verified Telegram user
    Given a phone number "+994501234567" is not registered
    When the sender requests a registration OTP for "+994501234567"
    And the sender submits the issued OTP code with verified initData for Telegram user 279058397
    Then a user is created for that phone number
    And that user is linked to Telegram user 279058397
