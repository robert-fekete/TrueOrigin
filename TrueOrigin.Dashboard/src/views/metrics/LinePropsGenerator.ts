export type LineTypeProps = { stroke: string, strokeDasharray: string | undefined }

export default class LinePropsGenerator {

    iter: number = 0;
    maxColors: number = 5;
    dashIter: number = 0;
    dashStyles = [
        "1 0",
        "7 5",
        "2 4"
    ];

    getNextLineProps(): LineTypeProps {
        
        this.iter++;
        if (this.iter > this.maxColors && this.dashIter < this.dashStyles.length) {
            this.iter = 1;
            this.dashIter++;
        }

        const props = {
            stroke: `var(--chart-${this.iter})`,
            strokeDasharray: this.dashStyles[this.dashIter],
        };

        return props;
    }
}