Feature: Sets of sentences
  Several sentences are replaced together or not at all.

  @NG-R031 @case:NG-73
  Scenario: One refused sentence keeps every original
    Given these original sentences
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout may decline. |
    When these rewordings are checked as one set
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout will decline. |
    Then the verdict is "refused"
    And the reasons are, in this order, "certainty-changed"
    And the texts to show are the originals

  @NG-R032 @case:NG-74
  Scenario: A missing sentence refuses the set
    Given these original sentences
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout may decline. |
    When these rewordings are checked as one set
      | index | text |
      | 0 | The gate is locked. |
    Then the verdict is "refused"
    And the reasons are, in this order, "set-mismatch"
    And the texts to show are the originals

  @NG-R032 @case:NG-75
  Scenario: A repeated index refuses the set
    Given these original sentences
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout may decline. |
    When these rewordings are checked as one set
      | index | text |
      | 0 | The gate is locked. |
      | 0 | Turnout may decline. |
    Then the verdict is "refused"
    And the reasons are, in this order, "set-mismatch"
    And the texts to show are the originals

  @NG-R032 @case:NG-76
  Scenario: Rewordings returned out of order are matched by index
    Given these original sentences
      | index | text |
      | 0 | The gate is locked. |
      | 1 | Turnout may decline. |
    When these rewordings are checked as one set
      | index | text |
      | 1 | Turnout may decline. |
      | 0 | The gate is locked. |
    Then the verdict is "accepted-by-checks"
    And no refusal reason is given
    And the texts to show are the rewordings, in index order
