"""
Mock device data for development and testing.

Provides sample IoT devices with commands and parameters
for precision agriculture scenarios.
"""

from app.models.device import Device, CommandDescription, Command, Parameter


# Mock device data
MOCK_DEVICES = {
    "sensor-temp-01": Device(
        identifier="sensor-temp-01",
        description="Sensor de Temperatura e Umidade - Estufa A",
        manufacturer="AgriTech Solutions",
        url="tcp://192.168.1.100:23",
        commands=[
            CommandDescription(
                operation="READ_TEMP",
                description="Lê a temperatura atual em graus Celsius",
                command=Command(
                    commandString="READ_TEMP",
                    parameters=[
                        Parameter(
                            name="unit",
                            description="Unidade de medida (celsius ou fahrenheit)"
                        )
                    ]
                )
            ),
            CommandDescription(
                operation="READ_HUMIDITY",
                description="Lê a umidade relativa do ar em percentual",
                command=Command(
                    commandString="READ_HUMIDITY",
                    parameters=[]
                )
            ),
            CommandDescription(
                operation="GET_STATUS",
                description="Retorna o status geral do sensor",
                command=Command(
                    commandString="GET_STATUS",
                    parameters=[]
                )
            )
        ]
    ),
    "valve-irrigation-01": Device(
        identifier="valve-irrigation-01",
        description="Válvula de Irrigação Automatizada - Setor 1",
        manufacturer="HydroControl Inc",
        url="tcp://192.168.1.101:23",
        commands=[
            CommandDescription(
                operation="SET_VALVE",
                description="Abre ou fecha a válvula de irrigação",
                command=Command(
                    commandString="SET_VALVE",
                    parameters=[
                        Parameter(
                            name="state",
                            description="Estado da válvula (open ou close)"
                        )
                    ]
                )
            ),
            CommandDescription(
                operation="GET_FLOW",
                description="Retorna a vazão atual em litros por minuto",
                command=Command(
                    commandString="GET_FLOW",
                    parameters=[]
                )
            ),
            CommandDescription(
                operation="SET_TIMER",
                description="Configura timer de irrigação automática",
                command=Command(
                    commandString="SET_TIMER",
                    parameters=[
                        Parameter(
                            name="duration",
                            description="Duração em minutos"
                        ),
                        Parameter(
                            name="start_time",
                            description="Horário de início (HH:MM)"
                        )
                    ]
                )
            )
        ]
    ),
    "sensor-soil-01": Device(
        identifier="sensor-soil-01",
        description="Sensor de Umidade do Solo - Área B",
        manufacturer="SoilTech Pro",
        url="tcp://192.168.1.102:23",
        commands=[
            CommandDescription(
                operation="READ_MOISTURE",
                description="Lê a umidade do solo em percentual",
                command=Command(
                    commandString="READ_MOISTURE",
                    parameters=[
                        Parameter(
                            name="depth",
                            description="Profundidade em centímetros (10, 20, ou 30)"
                        )
                    ]
                )
            ),
            CommandDescription(
                operation="CALIBRATE",
                description="Calibra o sensor de umidade",
                command=Command(
                    commandString="CALIBRATE",
                    parameters=[
                        Parameter(
                            name="mode",
                            description="Modo de calibração (dry ou wet)"
                        )
                    ]
                )
            ),
            CommandDescription(
                operation="GET_BATTERY",
                description="Retorna o nível de bateria em percentual",
                command=Command(
                    commandString="GET_BATTERY",
                    parameters=[]
                )
            )
        ]
    ),
    "weather-station-01": Device(
        identifier="weather-station-01",
        description="Estação Meteorológica - Central",
        manufacturer="WeatherPro Systems",
        url="tcp://192.168.1.103:23",
        commands=[
            CommandDescription(
                operation="GET_WEATHER",
                description="Retorna dados meteorológicos completos",
                command=Command(
                    commandString="GET_WEATHER",
                    parameters=[]
                )
            ),
            CommandDescription(
                operation="READ_WIND",
                description="Lê velocidade e direção do vento",
                command=Command(
                    commandString="READ_WIND",
                    parameters=[
                        Parameter(
                            name="unit",
                            description="Unidade de velocidade (kmh ou ms)"
                        )
                    ]
                )
            ),
            CommandDescription(
                operation="READ_RAIN",
                description="Lê precipitação acumulada",
                command=Command(
                    commandString="READ_RAIN",
                    parameters=[
                        Parameter(
                            name="period",
                            description="Período (hour, day, ou week)"
                        )
                    ]
                )
            )
        ]
    )
}


def get_all_device_identifiers():
    """Return list of all device identifiers."""
    return list(MOCK_DEVICES.keys())


def get_device_by_id(device_id: str):
    """
    Get device by identifier.
    
    Args:
        device_id: Device identifier
        
    Returns:
        Device object or None if not found
    """
    return MOCK_DEVICES.get(device_id)
