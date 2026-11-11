Feature: User registration via mobile OTP

  Scenario: Valid Azerbaijan number registers and returns tokens
    Given a phone number "+994501234567" is not registered
    When the sender requests a registration OTP for "+994501234567"
    And the sender submits the issued OTP code
    Then a user is created for that phone number
    And access and refresh tokens are returned
    And the same OTP cannot be used again

  Scenario: Expired OTP is rejected
    Given a registration OTP has been issued for "+994501234567"
    And the OTP expiry time has passed
    When the sender submits the issued OTP code
    Then verification is rejected with code "otp.expired"
    And no user is created

  Scenario: Wrong OTP locks out after 3 attempts
    Given a registration OTP has been issued for "+994501234567"
    When the sender submits a wrong OTP code 3 times
    Then verification is rejected with code "otp.locked"
    And submitting the issued OTP code is also rejected

  Scenario: Invalid phone number format is rejected
    When the sender requests a registration OTP for "not-a-phone"
    Then the request is rejected with code "phone.invalid"
    And no OTP is issued

  Scenario: Duplicate registration of an existing user is rejected
    Given a user is already registered with phone "+994501234567"
    When the sender requests a registration OTP for "+994501234567"
    Then the request is rejected with code "user.phone_already_registered"
    And the existing user remains the only user for that phone
