"""Original synthetic report fixtures; these tests never instantiate SDK objects."""
import copy
import importlib.util
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[2]
spec=importlib.util.spec_from_file_location('sdk_smoke',ROOT/'tools/Verify-CommunicationSdkSmoke.py')
smoke=importlib.util.module_from_spec(spec);spec.loader.exec_module(smoke)


class SdkSmokeReportTests(unittest.TestCase):
    def setUp(self):
        self.hashes={name:str(i)*64 for i,name in enumerate(smoke.DIRECT,1)}
        self.result={
            'Status':'PASS_WINDOWS_SDK_UNOPENED_SMOKE_NOT_SERIAL_IO_OR_DRIVER_ACCEPTANCE',
            'SourceFingerprint':'a'*64,'OSArchitecture':'Arm64','ProcessArchitecture':'Arm64',
            'Iterations':32,'Created':32,'DisposedEvents':32,'UnopenedChecks':96,'UnexpectedEvents':0,
            'RegistrationAndStartConstructedPorts':0,'JsonChecks':4,'DevicePortsOpened':False,
            'PortIoPerformed':False,'SerialCloseWakeupOrDrainAccepted':False,'ResolvedExportsInvoked':False,
            'VendorCodeReferencedOrExecuted':False,'CompleteProtocolOrNativeAbiAccepted':False,
            'MalformedJsonRejected':True,'Kernel32ExportsResolved':sorted(smoke.EXPORTS),
            'Assemblies':[{'Name':name,'File':name+'.dll','Sha256':value} for name,value in self.hashes.items()]}

    def verify(self):smoke.verify_runtime(self.result,'arm64','a'*64,self.hashes)

    def test_matching_original_fixture_passes_without_changing_its_scope(self):
        original=copy.deepcopy(self.result);self.verify();self.assertEqual(original,self.result)

    def test_stale_source_or_emulated_architecture_is_rejected(self):
        for key,value in [('SourceFingerprint','b'*64),('ProcessArchitecture','X64'),('OSArchitecture','X64')]:
            with self.subTest(key=key):
                original=self.result[key];self.result[key]=value
                with self.assertRaises(ValueError):self.verify()
                self.result[key]=original

    def test_port_activity_or_expanded_acceptance_cannot_receive_a_pass(self):
        for key in ['DevicePortsOpened','PortIoPerformed','SerialCloseWakeupOrDrainAccepted',
                    'ResolvedExportsInvoked','VendorCodeReferencedOrExecuted','CompleteProtocolOrNativeAbiAccepted']:
            self.result[key]=True
            with self.assertRaises(ValueError):self.verify()
            self.result[key]=False

    def test_leaked_objects_events_and_noninteger_counters_are_rejected(self):
        for key,value in [('DisposedEvents',31),('UnexpectedEvents',1),('RegistrationAndStartConstructedPorts',1),
                          ('RegistrationAndStartConstructedPorts',False),('UnopenedChecks',95),('JsonChecks',3)]:
            original=self.result[key];self.result[key]=value
            with self.assertRaises(ValueError):self.verify()
            self.result[key]=original

    def test_loaded_assembly_hash_missing_assembly_and_duplicate_exports_are_rejected(self):
        original=copy.deepcopy(self.result)
        self.result['Assemblies'][0]['Sha256']='f'*64
        with self.assertRaises(ValueError):self.verify()
        self.result=copy.deepcopy(original);self.result['Assemblies'].pop()
        with self.assertRaises(ValueError):self.verify()
        self.result=copy.deepcopy(original);self.result['Kernel32ExportsResolved'].append(self.result['Kernel32ExportsResolved'][0])
        with self.assertRaises(ValueError):self.verify()


if __name__=='__main__':unittest.main()
