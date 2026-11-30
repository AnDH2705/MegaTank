# Event scenery and departure

Thai-edit source: a31deca6. Verified in Unity 2022.3.62f3 on 2026-11-30.

The base CampTent PNG already matches Thai-edit's tent.png byte for byte. It is reused at the source's 10-unit canvas width. Upgrade and temporary-level events now use the imported upgrade_station.png at 9.6 units wide. Repair uses the source medical emblem. Roadside signboards are no longer created. Rescue cage behavior remains intact.

After event completion, the tank continues at the same speed used to approach the landmark (four times combat advance speed, or 1 unit/second when combat speed is zero). Departure lasts until the complete landmark passes the camera's left edge. Scenery stays fixed in world space and remains opaque while the tank and camera pass it. The next encounter begins only after clearance; pause, zero combat speed, panning and a camera resize are covered.

EventSceneryAudit and StageEventsAudit passed again after matching the travel speeds. StageProgressionAudit and OnboardingAudit passed for the original scenery integration. Player saves were restored by the audits. Screenshots show arrival, midway departure and the cleared landmark.
