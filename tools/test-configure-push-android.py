"""Exercise the public-config converter with synthetic values only."""
import copy
from pathlib import Path
import runpy
import unittest
import xml.etree.ElementTree as ET

converter = runpy.run_path(str(Path(__file__).with_name('configure-push-android.py')))['resources']

class ConfigurationTests(unittest.TestCase):
    def setUp(self):
        self.config = {
            'project_info': {'project_id': 'memotopia-b2742', 'project_number': '123456'},
            'client': [{'client_info': {'android_client_info': {'package_name': 'com.zogajretention.memotopia'},
                                         'mobilesdk_app_id': '1:123456:android:synthetic'},
                        'api_key': [{'current_key': 'synthetic&<value>'}]}],
        }

    def test_selects_package_and_round_trips_xml(self):
        other = copy.deepcopy(self.config['client'][0])
        other['client_info']['android_client_info']['package_name'] = 'other.application'
        self.config['client'].insert(0, other)
        values = {entry.attrib['name']: entry.text for entry in ET.fromstring(converter(self.config))}
        self.assertEqual(values['google_api_key'], 'synthetic&<value>')
        self.assertEqual(values['google_app_id'], '1:123456:android:synthetic')
        self.assertEqual(values['gcm_defaultSenderId'], '123456')
        self.assertEqual(values['project_id'], 'memotopia-b2742')

    def test_rejects_server_credentials(self):
        for marker in ({'type': 'service_account'}, {'private_key': 'synthetic'}):
            with self.assertRaises(ValueError):
                converter(dict(self.config, **marker))

    def test_rejects_wrong_project_or_missing_package(self):
        self.config['project_info']['project_id'] = 'another-project'
        with self.assertRaises(ValueError): converter(self.config)
        self.config['project_info']['project_id'] = 'memotopia-b2742'
        self.config['client'] = []
        with self.assertRaises(ValueError): converter(self.config)

    def test_rejects_ambiguous_or_incomplete_configuration(self):
        self.config['client'].append(copy.deepcopy(self.config['client'][0]))
        with self.assertRaises(ValueError): converter(self.config)
        self.config['client'].pop()
        self.config['client'][0]['api_key'] = []
        with self.assertRaises(ValueError): converter(self.config)

if __name__ == '__main__': unittest.main()
