"""Conservative header and value normalization."""
import re, unicodedata

ALIASES = {
 'origin': {'origen','origin','a','numero origen','numero de origen','numero_a','from','calling number'},
 'destination': {'destino','destination','b','numero destino','numero de destino','numero_b','to','called number'},
 'date': {'fecha','date','fecha llamada','fecha de llamada','datetime','fecha hora'},
 'time': {'hora','time','hora llamada'},
 'duration': {'duracion','duration','segundos','duracion segundos','duration seconds'},
 'type': {'tipo','type','servicio','service'},
 'message': {'mensaje','sms','contenido','message','text'},
 'direction': {'direccion','direction','sentido','in out'},
 'number': {'numero','number','msisdn','abonado','subscriber'},
 'province': {'provincia','province','estado','state'},
 'municipality': {'municipio','municipality','localidad'},
 'lac': {'lac','location area code'},
 'antenna': {'antena','celda','cell id','ci','cell'},
 'location': {'ubicacion','location','area','localidad'},
 'latitude': {'latitud','latitude','lat'},
 'longitude': {'longitud','longitude','lon','lng'},
}

def clean_header(value):
    s = unicodedata.normalize('NFKD', str(value or ''))
    s = ''.join(c for c in s if not unicodedata.combining(c)).lower()
    return re.sub(r'\s+', ' ', re.sub(r'[^a-z0-9]+', ' ', s)).strip()

def map_headers(headers):
    reverse = {clean_header(alias): key for key, aliases in ALIASES.items() for alias in aliases}
    result = {}
    for header in headers:
        key = reverse.get(clean_header(header))
        if key and key not in result: result[key] = header
    return result
