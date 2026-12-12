// Protocol reference: https://github.com/EthyMoney/Sennheiser-EPOS-USB-BusyLight-Control
const EPOS_VENDOR_ID = 0x1395;
const EPOS_PRODUCT_ID = 0x0074;
const EPOS_REPORT_ID = 0x01;

class EposBusyLight extends EventTarget {
  #device = null;
  #length = 0;
  #queue = Promise.resolve();

  constructor() {
    super();
    navigator.hid?.addEventListener("disconnect", event => {
      if (event.device === this.#device) {
        this.#device = null;
        this.dispatchEvent(new Event("change"));
      }
    });
  }

  get connected() { return this.#device?.opened === true; }
  get device() { return this.#device; }
  get reportLength() { return this.#length; }

  async connect() {
    if (!navigator.hid) throw new Error("WebHID is unavailable.");
    if (this.connected) return true;
    const devices = await navigator.hid.requestDevice({
      filters: [{ vendorId: EPOS_VENDOR_ID, productId: EPOS_PRODUCT_ID }]
    });
    if (!devices.length) return false;

    function reports(collections) {
      return collections.flatMap(collection => [
        ...collection.outputReports,
        ...reports(collection.children || [])
      ]);
    }

    for (const device of devices) {
      const report = reports(device.collections).find(report => report.reportId === EPOS_REPORT_ID);
      if (!report) continue;
      const length = Math.ceil(report.items.reduce((sum, item) =>
        sum + item.reportSize * item.reportCount, 0) / 8);
      if (length < 9 || length > 64) continue;
      await device.open();
      this.#device = device;
      this.#length = length;
      this.dispatchEvent(new Event("change"));
      return true;
    }
    throw new Error("Compatible HID output report not found.");
  }

  send(bytes) {
    const device = this.#device;
    const payload = new Uint8Array(this.#length);
    payload.set(bytes);
    const task = this.#queue.then(async () => {
      if (!device?.opened || device !== this.#device)
        throw new Error("Busylight is not connected.");
      await device.sendReport(EPOS_REPORT_ID, payload);
      this.dispatchEvent(new CustomEvent("report", { detail: [EPOS_REPORT_ID, ...payload] }));
    });
    this.#queue = task.catch(() => {});
    return task;
  }

  setColor(red, green, blue, enabled = true) {
    for (const value of [red, green, blue]) {
      if (!Number.isInteger(value) || value < 0 || value > 255)
        throw new RangeError("Invalid RGB value.");
    }
    return this.send([0x12, 0x02, red, green, blue, red, green, blue, enabled ? 1 : 0]);
  }

  off() { return this.setColor(0, 0, 0, false); }

  // Only the documented high-volume trigger is exposed; no guessed stop command.
  async ring() {
    await this.send([0x04, 0x06]);
    await new Promise(resolve => setTimeout(resolve, 500));
    await this.send([0x09, 0x04, 0x01, 0x03, 0x01]);
  }

  async disconnect() {
    const device = this.#device;
    try {
      if (device?.opened) await this.off();
    } finally {
      this.#device = null;
      if (device?.opened) await device.close();
      this.dispatchEvent(new Event("change"));
    }
  }
}
