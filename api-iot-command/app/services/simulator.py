"""One in-memory valve per agent process. Timers acknowledge settings only."""

from datetime import UTC, datetime


class Simulator:
    def __init__(self):
        self.open = True

    def execute(self, device_id, command, args):
        now = datetime.now(UTC).isoformat()
        value, unit = None, ""
        extra = {}
        match command:
            case "READ_TEMP":
                value, unit = (24.5, "°C") if args[0] == "celsius" else (76.1, "°F")
            case "READ_HUMIDITY":
                value, unit = 67, "%"
            case "GET_STATUS":
                value = "Ready"
                extra = {"status": "Ready"}
            case "GET_FLOW":
                value, unit = 18.6 if self.open else 0, "L/min"
            case "SET_VALVE":
                self.open = args[0] == "open"
                value = "Open" if self.open else "Closed"
            case "SET_TIMER":
                value, unit = int(args[0]), "min"
                extra = {"startTimeUtc": args[1]}
            case "READ_MOISTURE":
                value, unit = {"10": 32, "20": 38, "30": 43}[args[0]], "%"
            case "CALIBRATE":
                value = f"Calibrated ({args[0]})"
            case "GET_BATTERY":
                value, unit = 86, "%"
            case "GET_WEATHER":
                value, unit = 22.8, "°C"
                extra = {
                    "humidityPercent": 61,
                    "pressureHpa": 1014,
                    "conditions": "Clear",
                }
            case "READ_WIND":
                value, unit = (12.6, "km/h") if args[0] == "kmh" else (3.5, "m/s")
                extra = {"direction": "NW"}
            case "READ_RAIN":
                value, unit = {"hour": 0.4, "day": 4.2, "week": 19.8}[args[0]], "mm"
            case _:
                raise ValueError("Unsupported command")
        return dict(
            device_id=device_id,
            value=value,
            unit=unit,
            timestamp=now,
            simulated=True,
            **extra,
        )


simulator = Simulator()
