"""Read-only device catalog and the command schema shared by both transports."""

import re
from app.models.device import Device, CommandDescription, Command, Parameter


def choice(name, label, *options):
    return Parameter(name=name, description=label, options=list(options))


def operation(code, label, *params):
    return CommandDescription(
        operation=code,
        description=label,
        command=Command(commandString=code, parameters=list(params)),
    )


def device(
    identifier, description, location, category, manufacturer, *commands, available=True
):
    return Device(
        identifier=identifier,
        description=description,
        location=location,
        category=category,
        manufacturer=manufacturer,
        url=f"sim://{identifier}",
        commands=list(commands),
        available=available,
    )


status = operation("GET_STATUS", "Check sensor status")
MOCK_DEVICES = {
    item.identifier: item
    for item in [
        device(
            "sensor-temp-01",
            "Greenhouse A — Temperature Sensor",
            "Greenhouse A",
            "Climate",
            "AgriTech Solutions",
            operation(
                "READ_TEMP",
                "Read temperature",
                choice("unit", "Temperature unit", "celsius", "fahrenheit"),
            ),
            operation("READ_HUMIDITY", "Read relative humidity"),
            status,
        ),
        device(
            "sensor-soil-01",
            "Field B — Soil Moisture Sensor",
            "Field B",
            "Soil",
            "SoilTech Pro",
            operation(
                "READ_MOISTURE",
                "Read soil moisture",
                choice("depth", "Depth (cm)", "10", "20", "30"),
            ),
            operation(
                "CALIBRATE",
                "Calibrate sensor",
                choice("mode", "Calibration mode", "dry", "wet"),
            ),
            operation("GET_BATTERY", "Check battery level"),
        ),
        device(
            "weather-station-01",
            "Central Weather Station",
            "Central field",
            "Weather",
            "WeatherPro Systems",
            operation("GET_WEATHER", "Read weather conditions"),
            operation(
                "READ_WIND",
                "Read wind speed",
                choice("unit", "Speed unit", "kmh", "ms"),
            ),
            operation(
                "READ_RAIN",
                "Read rainfall",
                choice("period", "Accumulation period", "hour", "day", "week"),
            ),
        ),
        device(
            "valve-irrigation-01",
            "Irrigation Valve — Sector 1",
            "Sector 1",
            "Irrigation",
            "HydroControl Inc",
            operation("GET_FLOW", "Read flow rate"),
            operation(
                "SET_VALVE",
                "Control valve",
                choice("state", "Valve position", "open", "close"),
            ),
            operation(
                "SET_TIMER",
                "Set irrigation timer",
                Parameter(
                    name="duration",
                    description="Duration (minutes)",
                    type="integer",
                    minimum=1,
                    maximum=120,
                ),
                Parameter(
                    name="start_time", description="Start time (UTC)", type="time"
                ),
            ),
        ),
        device(
            "sensor-secondary-01",
            "Secondary Field Sensor",
            "South field",
            "Climate",
            "AgriTech Solutions",
            status,
            available=False,
        ),
    ]
}


def get_all_device_identifiers():
    return list(MOCK_DEVICES)


def get_device_by_id(device_id: str):
    return MOCK_DEVICES.get(device_id)


def validate_command(device_id, code, values):
    target = get_device_by_id(device_id)
    if not target:
        raise ValueError("Unknown device")
    if not target.available:
        raise ConnectionError("Sensor unavailable")
    action = next((item for item in target.commands if item.operation == code), None)
    if not action:
        raise ValueError("Unknown command")
    params = action.command.parameters
    if set(values) != {p.name for p in params}:
        raise ValueError("Unexpected or missing parameters")
    for p in params:
        value = values[p.name]
        if p.options and value not in p.options:
            raise ValueError(f"Invalid {p.name}")
        if p.type == "integer" and not (
            re.fullmatch("[1-9][0-9]{0,2}", value)
            and p.minimum <= int(value) <= p.maximum
        ):
            raise ValueError("Duration must be 1–120 minutes")
        if p.type == "time" and not re.fullmatch(
            "([01][0-9]|2[0-3]):[0-5][0-9]", value
        ):
            raise ValueError("Use HH:MM in UTC")
    return {p.name: values[p.name] for p in params}
