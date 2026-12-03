window.receiptEvidence = {
  "total": 55,
  "http": 25,
  "domain": 30,
  "first": "Assert.Equal() Failure: Values differ\nExpected: 10\nActual:   0",
  "run": "https://github.com/Gastry/muelle-doce/actions/runs/47117611648",
  "commit": "a67126f72322d50027fd1277d965dd9fdc4797a7",
  "tests": {
    "race": {
      "name": "TwentyConcurrentScansProduceOneMovement",
      "code": "Assert.Single(reports, result => result.Outcome == \"registered\");\nAssert.Equal(19, reports.Count(result => result.Outcome == \"duplicate\"));\nvar saved = await api.Read(session.Id);\nAssert.Equal(11, saved.Received);\nAssert.Single(saved.Events, movement => movement.Code == \"MD-011\" && movement.Kind == \"scan\");",
      "url": "https://github.com/Gastry/muelle-doce/blob/a67126f72322d50027fd1277d965dd9fdc4797a7/server/Tests/ReceptionHttpTests.cs#L76"
    },
    "retry": {
      "name": "RetryAfterLostResponseRecoversFirstTimestamp",
      "code": "Assert.Equal(\"duplicate\", retry!.Outcome);\nAssert.Equal(saved!.Session.Parcels, retry.Session.Parcels);\nAssert.Equal(saved.Session.Events, retry.Session.Events);",
      "url": "https://github.com/Gastry/muelle-doce/blob/a67126f72322d50027fd1277d965dd9fdc4797a7/server/Tests/ReceptionHttpTests.cs#L118"
    },
    "history": {
      "name": "HistorialInicialTrazaCadaBultoRecibido",
      "code": "Assert.Equal(10, scans.Length);\nAssert.Equal(received.Select(p => p.Code), scans.Select(e => e.Code));\nAssert.Equal(received.Select(p => p.At!.Value), scans.Select(e => e.At));\nAssert.Equal(\"opened\", session.Events[^1].Kind);\nAssert.Equal(11, session.Events.Count);",
      "url": "https://github.com/Gastry/muelle-doce/blob/a67126f72322d50027fd1277d965dd9fdc4797a7/server/Tests/ReceptionHttpTests.cs#L38"
    }
  }
};
