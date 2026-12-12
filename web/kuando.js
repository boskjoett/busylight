// Kuando USB HID protocol. WebHID supplies the report ID separately.
const KUANDO_VENDOR_ID = 0x27BB;
const MICROCHIP_VENDOR_ID = 0x04D8;
const REPORT_ID = 0;
const REPORT_LENGTH = 64;
const KEEP_ALIVE_INTERVAL = 8000;
const DEVICE_FILTERS = [
  ...[0x3BCA, 0x3BCB, 0x3BCE].map(productId => ({ vendorId: KUANDO_VENDOR_ID, productId })),
  { vendorId: MICROCHIP_VENDOR_ID, productId: 0xF848 }
];

export const TONES = Object.freeze({
  "Open Office": 0x88, "Quiet": 0x90, "Funky": 0x98,
  "Fairy Tale": 0xA0, "Kuando Train": 0xA8, "Telephone Nordic": 0xB0,
  "Telephone Original": 0xB8, "Telephone Pick Me Up": 0xC0, "Buzz": 0xD8
});

function integer(value, max) {
  if (!Number.isInteger(value) || value < 0 || value > max)
    throw new RangeError("Invalid protocol value.");
  return value;
}

function finish(report) {
  report.fill(0xFF, 58, 62);
  const checksum = report.slice(0, 62).reduce((sum, value) => sum + value, 0);
  report[62] = checksum >> 8;
  report[63] = checksum & 0xFF;
  return report;
}

// Timing values are in tenths of a second; RGB values are percentages.
export function createLightReport({ red = 0, green = 0, blue = 0, on = 50, off = 0, audio = 0 } = {}) {
  const report = new Uint8Array(REPORT_LENGTH);
  report.set([0x10, 1, integer(red, 100), integer(green, 100),
    integer(blue, 100), integer(on, 255), integer(off, 255), integer(audio, 255)]);
  return finish(report);
}

export function createKeepAliveReport() {
  const report = new Uint8Array(REPORT_LENGTH);
  report[0] = 0x8F;
  return finish(report);
}

export class KuandoBusyLight extends EventTarget {
  #device = null;
  #timer = null;
  #queue = Promise.resolve();
  #disconnectHandler = event => {
    if (event.device === this.#device) this.#reset();
  };

  get connected() { return this.#device?.opened === true; }
  get device() { return this.#device; }

  async connect() {
    if (!navigator.hid) throw new Error("WebHID requires a supported browser and secure context.");
    if (this.connected) return true;
    const [device] = await navigator.hid.requestDevice({ filters: DEVICE_FILTERS });
    if (!device) return false;
    try {
      await device.open();
      this.#device = device;
      navigator.hid.addEventListener("disconnect", this.#disconnectHandler);
      await this.off();
      this.#timer = setInterval(() => {
        this.send(createKeepAliveReport()).catch(error => {
          this.dispatchEvent(new CustomEvent("error", { detail: error }));
          this.disconnect().catch(() => {});
        });
      }, KEEP_ALIVE_INTERVAL);
      this.dispatchEvent(new Event("change"));
      return true;
    } catch (error) {
      this.#reset();
      if (device.opened) await device.close().catch(() => {});
      throw error;
    }
  }

  send(report) {
    const device = this.#device;
    const task = this.#queue.then(async () => {
      if (!device?.opened || device !== this.#device) throw new Error("Busylight is not connected.");
      await device.sendReport(REPORT_ID, report);
      this.dispatchEvent(new CustomEvent("report", { detail: report }));
    });
    this.#queue = task.catch(() => {});
    return task;
  }

  light(options) { return this.send(createLightReport(options)); }
  off() { return this.light({ audio: 0x80 }); }

  #reset() {
    clearInterval(this.#timer);
    this.#timer = null;
    this.#device = null;
    navigator.hid?.removeEventListener("disconnect", this.#disconnectHandler);
    this.dispatchEvent(new Event("change"));
  }

  async disconnect() {
    const device = this.#device;
    clearInterval(this.#timer);
    try {
      if (device?.opened) await this.off();
    } finally {
      this.#reset();
      if (device?.opened) await device.close();
    }
  }
}
