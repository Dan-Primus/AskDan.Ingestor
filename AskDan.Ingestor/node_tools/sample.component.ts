
        export class SampleComponent {
            title: string = 'Test';

            constructor() {}

            ngOnInit(): void {
                this.logMessage();
            }

            logMessage(): void {
                console.log('Hello from SampleComponent!');
            }
        }

        function globalHelper() {
            console.log('I am a helper');
        }
    