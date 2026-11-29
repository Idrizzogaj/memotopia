"""Install public Firebase Android configuration locally, without copying server credentials or signing files."""
import argparse
import json
from pathlib import Path
import shutil
import xml.etree.ElementTree as ET

PACKAGE = 'com.zogajretention.memotopia'
PROJECT = 'memotopia-b2742'

def resources(config):
    if config.get('type') == 'service_account' or 'private_key' in config:
        raise ValueError('This is a server credential. Use the Android google-services.json file instead.')
    info = config.get('project_info', {})
    if info.get('project_id') != PROJECT:
        raise ValueError('Firebase project does not match Memotopia.')
    clients = [client for client in config.get('client', []) if client.get('client_info', {}).get('android_client_info', {}).get('package_name') == PACKAGE]
    if len(clients) != 1:
        raise ValueError('Expected exactly one Memotopia Android client.')
    client = clients[0]
    keys = client.get('api_key', [])
    if not keys or not keys[0].get('current_key') or not client.get('client_info', {}).get('mobilesdk_app_id'):
        raise ValueError('Android configuration is incomplete.')
    values = {'google_app_id': client['client_info']['mobilesdk_app_id'], 'gcm_defaultSenderId': info['project_number'],
              'project_id': PROJECT, 'google_api_key': keys[0]['current_key']}
    document = ET.Element('resources')
    for name, value in values.items():
        ET.SubElement(document, 'string', {'name': name, 'translatable': 'false'}).text = str(value)
    return ET.tostring(document, encoding='utf-8', xml_declaration=True)

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--config', type=Path, required=True)
    parser.add_argument('--project', type=Path, required=True)
    args = parser.parse_args()
    project = args.project.resolve()
    if not (project/'Assets').is_dir() or not (project/'ProjectSettings/ProjectVersion.txt').is_file():
        raise ValueError('Select the existing Android staging Unity project.')
    output = resources(json.loads(args.config.read_text(encoding='utf-8-sig')))
    repository = Path(__file__).resolve().parents[1]
    source = repository/'frontend/Assets/Plugins/Android/MemotopiaPush.androidlib'
    target = project/'Assets/Plugins/Android/MemotopiaPush.androidlib'
    if source.resolve() != target.resolve():
        shutil.copytree(source, target, dirs_exist_ok=True)
        shutil.copyfile(Path(str(source)+'.meta'), Path(str(target)+'.meta'))
    destination = target/'res/values/push-provider.xml'
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_bytes(output)
    print('Installed local Firebase Android configuration. No signing files were accessed; no key values are printed.')

if __name__ == '__main__':
    try: main()
    except (ValueError, KeyError, OSError, json.JSONDecodeError) as error:
        raise SystemExit('Push configuration failed: ' + str(error))
