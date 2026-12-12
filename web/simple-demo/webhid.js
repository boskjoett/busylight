// USB Vendor IDs (see http://www.linux-usb.org/usb.ids)
const VENDOR_ID_KUANDO = 0x27BB;

const REPORT_ID = 0;  // 0 for Kuando, 1 for EPOS

// Devices to accept for headset call control integration
const DEVICE_FILTERS = [
  { vendorId: 0x27BB, productId: 0x3BCE},   // Kuando Busylight Alpha
  { vendorId: 0x27BB, productId: 0x3BCA},   // Kuando Busylight
  { vendorId: 0x1395, productId: 0x0074},   // EPOS/Sennheiser UI 20 BL Busylight
];

let activeDevice;
let statusField;
let dataTable;

function hasHidSupport() {
  if (!("hid" in navigator)) {
    alert("HID is not supported in this browser")
    return false;
  }

  return true;
}

async function selectDevice() {
  if (!hasHidSupport()) {
    return;
  }

  statusField = document.getElementById("status");
  dataTable = document.getElementById("dataTable");

  navigator.hid.addEventListener("connect", handleConnectedDevice);
  navigator.hid.addEventListener("disconnect", handleDisconnectedDevice);

  try {
    let devices = await navigator.hid.requestDevice({
      filters: DEVICE_FILTERS
    });

    if (devices.length == 0)
      return;

    activeDevice = devices[0];
    initDevice(activeDevice);
  } catch (error) {
    statusField.innerHTML = "No device selected";
  }
}

async function closeDevice() {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  console.log("Closing device");
  await activeDevice.close();
  activeDevice = null;
  statusField.innerHTML = "Device closed";
}

async function initDevice(device) {
  try {
    if (!device.opened) await device.open().then(() => {
      console.log("Opened device: " + device.productName);
      statusField.innerHTML = "Opened device " + device.productName;

      device.addEventListener("inputreport", handleInputReport);

      console.log(device.collections);

      //debugger;

      // Write HID collection info to console

      for (i = 0; i < device.collections.length; i++)
      {
        var collection = device.collections[i];

        console.log("---------------------------------");
        console.log("usagePage: 0x%s, usage: 0x%s", collection.usagePage.toString(16), collection.usage.toString(16));

        if (collection.usagePage === 0xFF00)
        {
          // Inspect input reports
          for (j = 0; j < collection.inputReports.length; j++)
          {
            var inputReport = collection.inputReports[j];
            var accumulatedReportSizeInBits = 0;

            console.log("-------------------------------------------")
            console.log("Usage page 0xFF00 input report with ID %d has these %d items:", inputReport.reportId, inputReport.items.length)
            for (k = 0; k < inputReport.items.length; k++)
            {
              var reportItem = inputReport.items[k];

              console.log("  -----------");
              console.log("  Report size (in bits): " + reportItem.reportSize);
              console.log("  Report count: " + reportItem.reportCount);
              console.log("  No. of usages: " + reportItem.usages.length);
              console.log("  Is absolute: " + reportItem.isAbsolute);

              for (l = 0; l < reportItem.usages.length; l++)
              {
                var usage = reportItem.usages[l]; // This is an unsigned long number
                usagePage = (usage >> 16) & 0xFFFF;
                usage = usage & 0xFFFF;

                console.log("    Usage[%d]: 0x%s - usage page: 0x%s, usage: 0x%s", 
                            l, reportItem.usages[l].toString(16), usagePage.toString(16), usage.toString(16));
              }  

              accumulatedReportSizeInBits += reportItem.reportCount * reportItem.reportSize;
            }  
          }    

          // Inspect output reports
          for (j = 0; j < collection.outputReports.length; j++)
          {
            var outputReport = collection.outputReports[j];
            var accumulatedReportSizeInBits = 0;

            console.log("-------------------------------------------")
            console.log("Usage page 0xFF00 output report with ID %d has these %d items:", outputReport.reportId, outputReport.items.length)
            for (k = 0; k < outputReport.items.length; k++)
            {
              var reportItem = outputReport.items[k];

              console.log("  -----------");
              console.log("  Report size (in bits): " + reportItem.reportSize);
              console.log("  Report count: " + reportItem.reportCount);
              console.log("  No. of usages: " + reportItem.usages.length);
              console.log("  Is absolute: " + reportItem.isAbsolute);

              for (l = 0; l < reportItem.usages.length; l++)
              {
                var usage = reportItem.usages[l]; // This is an unsigned long number
                usagePage = (usage >> 16) & 0xFFFF;
                usage = usage & 0xFFFF;

                console.log("    Usage[%d]: 0x%s - usage page: 0x%s, usage: 0x%s, bit offset: %d", 
                            l, reportItem.usages[l].toString(16), usagePage.toString(16), usage.toString(16), accumulatedReportSizeInBits);
              }  

              accumulatedReportSizeInBits += reportItem.reportCount * reportItem.reportSize;
            }
            
            var reportSizeInBytes = accumulatedReportSizeInBits / 8;

            console.log("  -----------");
            console.log("  accumulatedReportSizeInBits: " + accumulatedReportSizeInBits);
            console.log("  reportSizeInBytes: " + reportSizeInBytes);
          }    
        }
      }
    });

    console.log("--------------------------------------");

    window.addEventListener("onbeforeunload", async () => {
      console.log("Closing device");
      await device.close();
    });
  } catch (e) {
    alert("Could not open device: " + e);
  }
}

async function redOn() {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  try {
    var dataBuffer = new Uint8Array(64);
    dataBuffer[0] = 0x10;  // Jump to step 0
    dataBuffer[1] = 0x01;  // Repeat 1
    dataBuffer[2] = 100;   // 100% intensity red
    dataBuffer[3] = 0;     // 0% intensity green
    dataBuffer[4] = 0;     // 0% intensity blue
    dataBuffer[5] = 50;    // On for 5 seconds
    dataBuffer[6] = 0;     // Off for 0 seconds
    dataBuffer[7] = 0;     // Ingore audio settings

    dataBuffer[58] = 0xFF;
    dataBuffer[59] = 0xFF;
    dataBuffer[60] = 0xFF;
    dataBuffer[61] = 0xFF;

    var checksum = 0;
    for (i=0; i < 62; i++)
        checksum += dataBuffer[i];

    dataBuffer[62] = (checksum >> 8) & 0xFF;
    dataBuffer[63] = checksum & 0xFF;

    await activeDevice.sendReport(REPORT_ID, dataBuffer)
    statusField.innerHTML = "Red ON";
  } catch (e) {
    alert("sendReport exception: " + e);
  }
}

async function greenOn() {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  try {
    var dataBuffer = new Uint8Array(64);
    dataBuffer[0] = 0x10;  // Jump to step 0
    dataBuffer[1] = 0x01;  // Repeat 1
    dataBuffer[2] = 0;     // 0% intensity red
    dataBuffer[3] = 100;   // 100% intensity green
    dataBuffer[4] = 0;     // 0% intensity blue
    dataBuffer[5] = 50;    // On for 5 seconds
    dataBuffer[6] = 0;     // Off for 0 seconds
    dataBuffer[7] = 0;     // Ingore audio settings

    dataBuffer[58] = 0xFF;
    dataBuffer[59] = 0xFF;
    dataBuffer[60] = 0xFF;
    dataBuffer[61] = 0xFF;

    var checksum = 0;
    for (i=0; i < 62; i++)
        checksum += dataBuffer[i];

    dataBuffer[62] = (checksum >> 8) & 0xFF;
    dataBuffer[63] = checksum & 0xFF;

    await activeDevice.sendReport(REPORT_ID, dataBuffer)
    statusField.innerHTML = "Red ON";
  } catch (e) {
    alert("sendReport exception: " + e);
  }
}

async function blueOn() {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  try {
    var dataBuffer = new Uint8Array(64);
    dataBuffer[0] = 0x10;  // Jump to step 0
    dataBuffer[1] = 0x01;  // Repeat 1
    dataBuffer[2] = 0;     // 0% intensity red
    dataBuffer[3] = 0;     // 0% intensity green
    dataBuffer[4] = 100;   // 100% intensity blue
    dataBuffer[5] = 50;    // On for 5 seconds
    dataBuffer[6] = 0;     // Off for 0 seconds
    dataBuffer[7] = 0;     // Ingore audio settings

    dataBuffer[58] = 0xFF;
    dataBuffer[59] = 0xFF;
    dataBuffer[60] = 0xFF;
    dataBuffer[61] = 0xFF;

    var checksum = 0;
    for (i=0; i < 62; i++)
        checksum += dataBuffer[i];

    dataBuffer[62] = (checksum >> 8) & 0xFF;
    dataBuffer[63] = checksum & 0xFF;

    await activeDevice.sendReport(REPORT_ID, dataBuffer)
    statusField.innerHTML = "Red ON";
  } catch (e) {
    alert("sendReport exception: " + e);
  }
}

async function allOff() {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  try {
    var dataBuffer = new Uint8Array(64);
    dataBuffer[0] = 0x10;  // Jump to step 0
    dataBuffer[1] = 0x01;  // Repeat 1
    dataBuffer[2] = 0;     // 0% intensity red
    dataBuffer[3] = 0;     // 0% intensity green
    dataBuffer[4] = 0;     // 0% intensity blue
    dataBuffer[5] = 0;     // On for 5 seconds
    dataBuffer[6] = 0;     // Off for 0 seconds
    dataBuffer[7] = 0;     // Ingore audio settings

    dataBuffer[58] = 0xFF;
    dataBuffer[59] = 0xFF;
    dataBuffer[60] = 0xFF;
    dataBuffer[61] = 0xFF;

    var checksum = 0;
    for (i=0; i < 62; i++)
        checksum += dataBuffer[i];

    dataBuffer[62] = (checksum >> 8) & 0xFF;
    dataBuffer[63] = checksum & 0xFF;

    await activeDevice.sendReport(REPORT_ID, dataBuffer)
    statusField.innerHTML = "Red ON";
  } catch (e) {
    alert("sendReport exception: " + e);
  }
}

function showCollections(e) {
  if (activeDevice == null || !activeDevice.opened) 
    return;

  try {
    var collections = activeDevice.collections;

    console.log(collections);

  } catch (e) {
    alert("Exception: " + e);
  }
}

function handleConnectedDevice(e) {
  console.log("Device connected: " + e.device.productName);
}

function handleDisconnectedDevice(e) {
  console.log("Device disconnected: " + e.device.productName);
}

function handleInputReport(e) {
  var inputData = new Uint8Array(e.data.buffer);

  console.log(e.device.productName + ": Input from report ID " + e.reportId);
  console.log("Input data: " + inputData);

  addTableRow(e.reportId, inputData);

  // Determine which HID collection the input belongs to
  var collection = e.device.collections.find(candidate =>
    null != (
      candidate.inputReports.find(inputReport =>
        inputReport.reportId === e.reportId
      )
    )
  );

  if (collection == null)
  {
    console.log("Collection not found");
    return;  
  }

  console.log(`Input from usagePage: 0x${collection.usagePage.toString(16)}, usage: 0x${collection.usage.toString(16)}, inputData[0]: ${inputData[0]}`);
}

function addTableRow(cell1Text, cell2Text) {

  var rowCnt = dataTable.rows.length;    // get the number of rows.
  var tr = dataTable.insertRow(rowCnt);  // table row.

  var td1 = document.createElement('td');
  td1 = tr.insertCell(0);
  td1.innerHTML = cell1Text;

  var td2 = document.createElement('td');
  td2 = tr.insertCell(1);
  td2.innerHTML = cell2Text;
}
