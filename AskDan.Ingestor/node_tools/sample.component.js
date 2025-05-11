"use strict";
Object.defineProperty(exports, "__esModule", { value: true });
exports.SampleComponent = void 0;
var SampleComponent = /** @class */ (function () {
    function SampleComponent() {
        this.title = 'Test';
    }
    SampleComponent.prototype.ngOnInit = function () {
        this.logMessage();
    };
    SampleComponent.prototype.logMessage = function () {
        console.log('Hello from SampleComponent!');
    };
    return SampleComponent;
}());
exports.SampleComponent = SampleComponent;
function globalHelper() {
    console.log('I am a helper');
}
//# sourceMappingURL=sample.component.js.map