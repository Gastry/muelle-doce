window.receiptEvidence = {
  "total": 94,
  "http": 47,
  "domain": 47,
  "first": "Assert.Equal() Failure: Values differ\nExpected: 10\nActual:   0",
  "run": "https://github.com/Gastry/muelle-doce/actions/runs/47131211121",
  "commit": "659a8f06c06c03ae4ee26ec85d075aebea978cf3",
  "tests": {
    "race": {
      "name": "TwentyConcurrentScansProduceOneMovement",
      "code": "Assert.Single(reports, result => result.Outcome == \"registered\");\nAssert.Equal(19, reports.Count(result => result.Outcome == \"duplicate\"));\nvar saved = await api.Read(session.Id);\nAssert.Equal(11, saved.Received);\nAssert.Single(saved.Events, movement => movement.Code == \"MD-011\" && movement.Kind == \"scan\");",
      "url": "https://github.com/Gastry/muelle-doce/blob/659a8f06c06c03ae4ee26ec85d075aebea978cf3/server/Tests/ReceptionHttpTests.cs#L136"
    },
    "retry": {
      "name": "RetryAfterLostResponseRecoversFirstTimestamp",
      "code": "Assert.Equal(\"duplicate\", retry!.Outcome);\nAssert.Equal(saved!.Session.Parcels, retry.Session.Parcels);\nAssert.Equal(saved.Session.Events, retry.Session.Events);",
      "url": "https://github.com/Gastry/muelle-doce/blob/659a8f06c06c03ae4ee26ec85d075aebea978cf3/server/Tests/ReceptionHttpTests.cs#L178"
    },
    "history": {
      "name": "HistorialInicialTrazaCadaBultoRecibido",
      "code": "Assert.Equal(10, scans.Length);\nAssert.Equal(received.Select(p => p.Code), scans.Select(e => e.Code));\nAssert.Equal(received.Select(p => p.At!.Value), scans.Select(e => e.At));\nAssert.Equal(\"opened\", session.Events[^1].Kind);\nAssert.Equal(11, session.Events.Count);",
      "url": "https://github.com/Gastry/muelle-doce/blob/659a8f06c06c03ae4ee26ec85d075aebea978cf3/server/Tests/ReceptionHttpTests.cs#L98"
    },
    "revision": {
      "name": "ConcurrentDecisionsGiveOneWinnerAndOnePreconditionFailure",
      "code": "using var rejected = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.PreconditionFailed);\nawait AssertProblem(rejected, 412);\nvar final = await api.Http.GetFromJsonAsync<ShiftState>(Shift(id));\nAssert.Equal(2, final!.Revision);\nAssert.Single(final.History);",
      "url": "https://github.com/Gastry/muelle-doce/blob/659a8f06c06c03ae4ee26ec85d075aebea978cf3/server/Tests/ShiftHttpTests.cs#L99"
    }
  },
  "contract": 38,
  "browser": 17,
  "acceptanceRun": "https://github.com/Gastry/muelle-doce/actions/runs/47131211167"
};
